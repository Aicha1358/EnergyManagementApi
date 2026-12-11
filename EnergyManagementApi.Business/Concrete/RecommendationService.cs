using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Recommendations;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Recommendations;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class RecommendationService : IRecommendationService
    {
        public const int AnalysisDays = 30;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Recommendation> _recommendationRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Tariff> _tariffRepository;
        private readonly IEnumerable<IRecommendationRule> _rules;
        private readonly IValidator<UpdateRecommendationStatusRequest> _statusValidator;
        private readonly TimeProvider _timeProvider;

        public RecommendationService(
            IConsumptionSourceService sourceService,
            IHouseAccessService houseAccessService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Recommendation> recommendationRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Tariff> tariffRepository,
            IEnumerable<IRecommendationRule> rules,
            IValidator<UpdateRecommendationStatusRequest> statusValidator,
            TimeProvider timeProvider)
        {
            _sourceService = sourceService;
            _houseAccessService = houseAccessService;
            _readingRepository = readingRepository;
            _recommendationRepository = recommendationRepository;
            _deviceRepository = deviceRepository;
            _tariffRepository = tariffRepository;
            _rules = rules;
            _statusValidator = statusValidator;
            _timeProvider = timeProvider;
        }

        public async Task<RecommendationListDto> GenerateAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var context = await BuildContextAsync(source, cancellationToken);
            var candidates = _rules.SelectMany(rule => rule.Evaluate(context)).ToList();

            var existing = (await _recommendationRepository.GetWhere(p => p.HouseId == houseId)).ToList();
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var added = new List<Recommendation>();

            foreach (var candidate in candidates)
            {
                var match = existing.FirstOrDefault(r => r.RecType == candidate.Type && r.DeviceId == candidate.DeviceId);
                if (match is null)
                {
                    added.Add(new Recommendation
                    {
                        HouseId = houseId,
                        DeviceId = candidate.DeviceId,
                        OutletId = candidate.OutletId,
                        RecType = candidate.Type,
                        Message = candidate.Message,
                        EstSavingKwh = Math.Round(candidate.SavingKwh, 2),
                        EstSavingTl = Math.Round(candidate.SavingTl, 2),
                        Status = RecommendationStatus.Pending,
                        CreatedAt = now
                    });
                }
                else if (match.Status == RecommendationStatus.Pending)
                {
                    // Same advice, fresher figures. Applied or rejected advice is the user's decision: left as is.
                    match.OutletId = candidate.OutletId;
                    match.Message = candidate.Message;
                    match.EstSavingKwh = Math.Round(candidate.SavingKwh, 2);
                    match.EstSavingTl = Math.Round(candidate.SavingTl, 2);
                    match.CreatedAt = now;
                }
            }

            var stale = existing
                .Where(r => r.Status == RecommendationStatus.Pending
                            && !candidates.Any(c => c.Type == r.RecType && c.DeviceId == r.DeviceId))
                .ToList();
            if (stale.Count > 0)
            {
                await _recommendationRepository.DeleteRangeAsync(stale, cancellationToken);
            }
            if (added.Count > 0)
            {
                await _recommendationRepository.AddRangeAsync(added, cancellationToken);
            }
            await _recommendationRepository.SaveChangesAsync(cancellationToken);

            return await ListAsync(houseId, null);
        }

        public async Task<RecommendationListDto> GetByHouseAsync(int houseId, RecommendationStatus? status, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            return await ListAsync(houseId, status);
        }

        public async Task<RecommendationDto> SetStatusAsync(int recommendationId, UpdateRecommendationStatusRequest request, CancellationToken cancellationToken = default)
        {
            await _statusValidator.EnsureValidAsync(request, cancellationToken);
            var recommendation = await _recommendationRepository.GetFirstOrDefaultAsync(p => p.RecommendationId == recommendationId, p => p.Device)
                                 ?? throw new NotFoundException("Recommendation not found.");
            try
            {
                await _houseAccessService.GetEditableHouseAsync(recommendation.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new NotFoundException("Recommendation not found.");
            }

            recommendation.Status = request.Status;
            await _recommendationRepository.UpdateAsync(recommendation, cancellationToken);
            return ToDto(recommendation);
        }

        private async Task<RecommendationContext> BuildContextAsync(ConsumptionSource source, CancellationToken cancellationToken)
        {
            var from = source.AsOf.AddDays(-(AnalysisDays - 1));
            if (from < source.Simulation.StartDate)
            {
                from = source.Simulation.StartDate;
            }
            var houseId = source.House.HouseId;
            var hourly = await _readingRepository.GetHourlyConsumerTotalsAsync(source.Simulation.SimulationId, from, source.AsOf, cancellationToken);
            var devices = (await _deviceRepository.GetWhere(p => p.HouseId == houseId, p => p.Category)).ToDictionary(d => d.DeviceId);

            var appliances = hourly
                .Where(h => h.DeviceId.HasValue && devices.ContainsKey(h.DeviceId.Value))
                .GroupBy(h => h.DeviceId!.Value)
                .Select(g =>
                {
                    var total = new decimal[24];
                    var standby = new decimal[24];
                    foreach (var row in g)
                    {
                        total[row.Hour] += row.TotalKwh;
                        standby[row.Hour] += row.StandbyKwh;
                    }
                    var mainOutlet = g.GroupBy(r => r.OutletId).OrderByDescending(o => o.Sum(r => r.TotalKwh)).First().Key;
                    return new ApplianceUsage { Device = devices[g.Key], OutletId = mainOutlet, TotalKwhByHour = total, StandbyKwhByHour = standby };
                })
                .ToList();

            var houseByHour = new decimal[24];
            foreach (var row in hourly)
            {
                houseByHour[row.Hour] += row.TotalKwh;
            }

            var tariffs = (await _tariffRepository.GetWhere(p => true, p => p.TariffRates))
                .OrderBy(t => t.TariffId)
                .Select(t => new TariffPrices(t, TariffPricing.BuildHourlyPrices(t.TariffRates)))
                .ToList();

            return new RecommendationContext
            {
                House = source.House,
                WindowDays = source.AsOf.DayNumber - from.DayNumber + 1,
                Appliances = appliances,
                HouseKwhByHour = houseByHour,
                CurrentTariff = tariffs.First(t => t.Tariff.TariffId == source.House.TariffId),
                AllTariffs = tariffs
            };
        }

        private async Task<RecommendationListDto> ListAsync(int houseId, RecommendationStatus? status)
        {
            var all = (await _recommendationRepository.GetWhere(p => p.HouseId == houseId, p => p.Device)).ToList();
            var pending = all.Where(r => r.Status == RecommendationStatus.Pending).ToList();
            var applied = all.Where(r => r.Status == RecommendationStatus.Applied).ToList();

            return new RecommendationListDto
            {
                HouseId = houseId,
                PendingSavingKwh = pending.Sum(r => r.EstSavingKwh),
                PendingSavingTl = pending.Sum(r => r.EstSavingTl),
                AppliedSavingKwh = applied.Sum(r => r.EstSavingKwh),
                AppliedSavingTl = applied.Sum(r => r.EstSavingTl),
                Items = all
                    .Where(r => status is null || r.Status == status)
                    .OrderBy(r => r.Status)
                    .ThenByDescending(r => r.EstSavingTl)
                    .Select(ToDto)
                    .ToList()
            };
        }

        private static RecommendationDto ToDto(Recommendation r) => new()
        {
            RecommendationId = r.RecommendationId,
            HouseId = r.HouseId,
            DeviceId = r.DeviceId,
            DeviceName = r.Device?.DeviceName,
            OutletId = r.OutletId,
            RecType = r.RecType,
            Message = r.Message,
            EstSavingKwh = r.EstSavingKwh,
            EstSavingTl = r.EstSavingTl,
            Status = r.Status,
            CreatedAt = r.CreatedAt
        };
    }
}
