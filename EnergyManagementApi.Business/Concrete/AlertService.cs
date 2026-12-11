using System.Net;
using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Alerts;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using Microsoft.Extensions.Logging;

namespace EnergyManagementApi.Business.Concrete
{
    public class AlertService : IAlertService
    {
        /// <summary>Abnormal days and unidentified loads are looked for in the last 30 days up to AsOf.</summary>
        public const int CheckDays = 30;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Alert> _alertRepository;
        private readonly IGenericRepository<ConsumptionGoal> _goalRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<User> _userRepository;
        private readonly IEmailService _emailService;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<AlertService> _logger;

        public AlertService(
            IConsumptionSourceService sourceService,
            IHouseAccessService houseAccessService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Alert> alertRepository,
            IGenericRepository<ConsumptionGoal> goalRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<User> userRepository,
            IEmailService emailService,
            TimeProvider timeProvider,
            ILogger<AlertService> logger)
        {
            _sourceService = sourceService;
            _houseAccessService = houseAccessService;
            _readingRepository = readingRepository;
            _alertRepository = alertRepository;
            _goalRepository = goalRepository;
            _outletRepository = outletRepository;
            _templateRepository = templateRepository;
            _userRepository = userRepository;
            _emailService = emailService;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<IReadOnlyList<AlertDto>> CheckHouseAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var simulationId = source.Simulation.SimulationId;
            var from = Later(source.AsOf.AddDays(-(CheckDays - 1)), source.Simulation.StartDate);

            var goals = (await _goalRepository.GetWhere(p => p.HouseId == houseId)).ToDictionary(g => g.GoalMonth);
            var days = await _readingRepository.GetDailyTotalsAsync(simulationId, Earlier(from.AddDays(-AlertRules.AbnormalBaselineDays), FirstOfMonth(from)), source.AsOf, cancellationToken);

            var candidates = new List<AlertCandidate>();
            for (var month = FirstOfMonth(from); month <= source.AsOf; month = month.AddMonths(1))
            {
                if (goals.TryGetValue(month, out var goal))
                {
                    candidates.AddRange(AlertRules.Goal(goal, days.Where(d => FirstOfMonth(d.Date) == month).ToList()));
                }
            }
            candidates.AddRange(AlertRules.Abnormal(days, from));

            var loads = await _readingRepository.GetUnidentifiedLoadsAsync(simulationId, from, source.AsOf, cancellationToken);
            if (loads.Count > 0)
            {
                var templates = (await _templateRepository.GetAllAsync(cancellationToken)).ToList();
                candidates.AddRange(AlertRules.Unidentified(loads, templates, await OutletNamesAsync(houseId),
                    date => !goals.TryGetValue(FirstOfMonth(date), out var g) || g.AlertUnidentified));
            }

            return await StoreAsync(source.House, candidates, cancellationToken);
        }

        public async Task EvaluateGoalAsync(int goalId, CancellationToken cancellationToken = default)
        {
            var goal = await _goalRepository.GetFirstOrDefaultAsync(p => p.GoalId == goalId)
                       ?? throw new NotFoundException("Goal not found.");
            ConsumptionSource source;
            try
            {
                source = await _sourceService.ResolveAsync(goal.HouseId, new ConsumptionQuery(), cancellationToken);
            }
            catch (NotFoundException)
            {
                return; // no consumption data yet
            }

            var monthEnd = goal.GoalMonth.AddMonths(1).AddDays(-1);
            var from = Later(goal.GoalMonth, source.Simulation.StartDate);
            var to = monthEnd < source.AsOf ? monthEnd : source.AsOf;
            if (from > to)
            {
                return; // the latest data does not cover this month
            }
            var days = await _readingRepository.GetDailyTotalsAsync(source.Simulation.SimulationId, from, to, cancellationToken);
            await StoreAsync(source.House, AlertRules.Goal(goal, days).ToList(), cancellationToken);
        }

        public async Task<AlertListDto> GetByHouseAsync(int houseId, bool unreadOnly, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var alerts = (await _alertRepository.GetWhere(p => p.HouseId == houseId)).ToList();
            var outletNames = await OutletNamesAsync(houseId);
            return new AlertListDto
            {
                HouseId = houseId,
                UnreadCount = alerts.Count(a => !a.IsRead),
                Items = alerts.Where(a => !unreadOnly || !a.IsRead)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.AlertId)
                    .Select(a => ToDto(a, outletNames))
                    .ToList()
            };
        }

        public async Task MarkReadAsync(int alertId, CancellationToken cancellationToken = default)
        {
            var alert = await FindAsync(alertId, cancellationToken);
            if (!alert.IsRead)
            {
                alert.IsRead = true;
                await _alertRepository.UpdateAsync(alert, cancellationToken);
            }
        }

        public async Task<int> MarkAllReadAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var unread = (await _alertRepository.GetWhere(p => p.HouseId == houseId && !p.IsRead)).ToList();
            foreach (var alert in unread)
            {
                alert.IsRead = true;
            }
            if (unread.Count > 0)
            {
                await _alertRepository.SaveChangesAsync(cancellationToken);
            }
            return unread.Count;
        }

        public async Task DeleteAsync(int alertId, CancellationToken cancellationToken = default)
        {
            var alert = await FindAsync(alertId, cancellationToken);
            await _alertRepository.DeleteRangeAsync(new[] { alert }, cancellationToken);
        }

        /// <summary>Saves the candidates not raised before and emails them in one message if the owner wants emails.</summary>
        private async Task<IReadOnlyList<AlertDto>> StoreAsync(House house, IReadOnlyList<AlertCandidate> candidates, CancellationToken cancellationToken)
        {
            if (candidates.Count == 0)
            {
                return Array.Empty<AlertDto>();
            }
            var existing = (await _alertRepository.GetWhere(p => p.HouseId == house.HouseId))
                .Select(a => (a.AlertType, a.Message)).ToHashSet();
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var fresh = candidates
                .Where(c => !existing.Contains((c.Type, c.Message)))
                .DistinctBy(c => (c.Type, c.Message))
                .Select(c => new Alert { HouseId = house.HouseId, OutletId = c.OutletId, AlertType = c.Type, Message = c.Message, CreatedAt = now })
                .ToList();
            if (fresh.Count == 0)
            {
                return Array.Empty<AlertDto>();
            }
            await _alertRepository.AddRangeAsync(fresh, cancellationToken);

            var owner = await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == house.UserId);
            if (owner is { EmailNotifications: true } && !string.IsNullOrWhiteSpace(owner.Email))
            {
                try
                {
                    await _emailService.SendAsync(owner.Email, $"Energy alerts for {house.HouseName}", EmailBody(house, fresh), cancellationToken);
                    foreach (var alert in fresh)
                    {
                        alert.EmailSent = true;
                    }
                    await _alertRepository.SaveChangesAsync(cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Alert email for house {HouseId} could not be sent.", house.HouseId);
                }
            }

            var outletNames = await OutletNamesAsync(house.HouseId);
            return fresh.Select(a => ToDto(a, outletNames)).ToList();
        }

        private static string EmailBody(House house, IEnumerable<Alert> alerts)
            => $"<p>New alerts for <b>{WebUtility.HtmlEncode(house.HouseName)}</b>:</p><ul>"
               + string.Concat(alerts.Select(a => $"<li>{WebUtility.HtmlEncode(a.Message)}</li>"))
               + "</ul><p>You can turn these emails off on your profile page.</p>";

        private async Task<Alert> FindAsync(int alertId, CancellationToken cancellationToken)
        {
            var alert = await _alertRepository.GetFirstOrDefaultAsync(p => p.AlertId == alertId)
                        ?? throw new NotFoundException("Alert not found.");
            try
            {
                await _houseAccessService.GetEditableHouseAsync(alert.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new NotFoundException("Alert not found.");
            }
            return alert;
        }

        private async Task<IReadOnlyDictionary<int, string>> OutletNamesAsync(int houseId)
            => (await _outletRepository.GetWhere(p => p.Room!.HouseId == houseId)).ToDictionary(o => o.OutletId, o => o.OutletName);

        private static AlertDto ToDto(Alert a, IReadOnlyDictionary<int, string> outletNames) => new()
        {
            AlertId = a.AlertId,
            HouseId = a.HouseId,
            OutletId = a.OutletId,
            OutletName = a.OutletId.HasValue && outletNames.TryGetValue(a.OutletId.Value, out var name) ? name : null,
            AlertType = a.AlertType,
            Message = a.Message,
            IsRead = a.IsRead,
            EmailSent = a.EmailSent,
            CreatedAt = a.CreatedAt
        };

        private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
        private static DateOnly Later(DateOnly a, DateOnly b) => a > b ? a : b;
        private static DateOnly Earlier(DateOnly a, DateOnly b) => a < b ? a : b;
    }
}
