using System.Text.RegularExpressions;
using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Reports;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class ReportService : IReportService
    {
        private readonly IConsumptionSourceService _sourceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Tariff> _tariffRepository;
        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<ConsumptionGoal> _goalRepository;
        private readonly IGenericRepository<Recommendation> _recommendationRepository;
        private readonly IReportPdfRenderer _pdfRenderer;
        private readonly TimeProvider _timeProvider;

        public ReportService(
            IConsumptionSourceService sourceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Tariff> tariffRepository,
            IGenericRepository<User> userRepository,
            IGenericRepository<ConsumptionGoal> goalRepository,
            IGenericRepository<Recommendation> recommendationRepository,
            IReportPdfRenderer pdfRenderer,
            TimeProvider timeProvider)
        {
            _sourceService = sourceService;
            _readingRepository = readingRepository;
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _deviceRepository = deviceRepository;
            _tariffRepository = tariffRepository;
            _userRepository = userRepository;
            _goalRepository = goalRepository;
            _recommendationRepository = recommendationRepository;
            _pdfRenderer = pdfRenderer;
            _timeProvider = timeProvider;
        }

        public async Task<ReportDto> GetAsync(int houseId, ReportQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var house = source.House;
            var simulation = source.Simulation;
            var from = query.From ?? source.MonthStart;
            if (from < simulation.StartDate || from > source.AsOf)
            {
                throw new BusinessRuleException($"The start date must be between {simulation.StartDate:yyyy-MM-dd} and {source.AsOf:yyyy-MM-dd}.");
            }
            var to = source.AsOf;
            var days = to.DayNumber - from.DayNumber + 1;

            var layout = await HouseLayoutLoader.LoadAsync(houseId, _roomRepository, _outletRepository, _deviceRepository);
            var consumers = await _readingRepository.GetConsumerTotalsAsync(simulation.SimulationId, from, to, cancellationToken);
            var daily = await _readingRepository.GetDailyTotalsAsync(simulation.SimulationId, from, to, cancellationToken);
            var totalKwh = consumers.Sum(c => c.TotalKwh);
            var totalCost = consumers.Sum(c => c.CostTl);

            var tariff = await _tariffRepository.GetFirstOrDefaultAsync(p => p.TariffId == house.TariffId);
            var owner = await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == house.UserId);
            var goals = (await _goalRepository.GetWhere(p => p.HouseId == houseId)).ToDictionary(g => (g.GoalMonth.Year, g.GoalMonth.Month));
            var recommendations = (await _recommendationRepository.GetWhere(p => p.HouseId == houseId && p.Status != RecommendationStatus.Rejected))
                .OrderBy(r => r.Status == RecommendationStatus.Pending ? 0 : 1).ThenByDescending(r => r.EstSavingTl)
                .ToList();

            var appliances = layout.ToAppliances(consumers, days);
            var applianceCountByRoom = appliances.Where(a => a.DeviceId.HasValue && a.RoomId.HasValue)
                .GroupBy(a => a.RoomId!.Value).ToDictionary(g => g.Key, g => g.Count());

            var rooms = consumers
                .GroupBy(c => c.DeviceId.HasValue ? layout.RoomOf(c.OutletId) : null)
                .Select(g =>
                {
                    var roomId = g.Key;
                    layout.Rooms.TryGetValue(roomId ?? 0, out var room);
                    var kwh = g.Sum(c => c.TotalKwh);
                    return new ReportRoomDto
                    {
                        RoomId = roomId,
                        RoomName = room?.RoomName ?? HouseLayout.UnidentifiedName,
                        RoomType = room?.RoomType,
                        ApplianceCount = roomId.HasValue ? applianceCountByRoom.GetValueOrDefault(roomId.Value) : 0,
                        TotalKwh = ConsumptionMath.Kwh(kwh),
                        CostTl = ConsumptionMath.Tl(g.Sum(c => c.CostTl)),
                        SharePercent = ConsumptionMath.Percent(kwh, totalKwh)
                    };
                })
                .OrderByDescending(r => r.TotalKwh)
                .ToList();

            return new ReportDto
            {
                HouseId = house.HouseId,
                HouseName = house.HouseName,
                OwnerName = owner?.FullName ?? string.Empty,
                City = house.City,
                Address = house.Address,
                AreaM2 = house.AreaM2,
                ResidentCount = house.ResidentCount,
                HouseType = house.HouseType,
                HeatingType = house.HeatingType,
                TariffName = tariff?.TariffName ?? string.Empty,
                SimulationId = simulation.SimulationId,
                Scenario = simulation.Scenario,
                From = from,
                To = to,
                Days = days,
                GeneratedAt = _timeProvider.GetUtcNow().UtcDateTime,
                TotalKwh = ConsumptionMath.Kwh(totalKwh),
                TotalCostTl = ConsumptionMath.Tl(totalCost),
                StandbyKwh = ConsumptionMath.Kwh(consumers.Sum(c => c.StandbyKwh)),
                DailyAverageKwh = ConsumptionMath.Kwh(totalKwh / days),
                DailyAverageCostTl = ConsumptionMath.Tl(totalCost / days),
                KwhPerM2 = house.AreaM2 > 0 ? ConsumptionMath.Kwh(totalKwh / house.AreaM2) : 0,
                Rooms = rooms,
                Appliances = appliances.Select(a =>
                {
                    layout.Devices.TryGetValue(a.DeviceId ?? 0, out var device);
                    return new ReportApplianceDto
                    {
                        DeviceId = a.DeviceId,
                        DeviceName = a.DeviceName,
                        CategoryName = a.CategoryName,
                        RoomName = a.RoomName,
                        EnergyClass = device?.EnergyClass,
                        RatedPowerW = device?.RatedPowerW,
                        TotalKwh = a.TotalKwh,
                        StandbyKwh = a.StandbyKwh,
                        CostTl = a.CostTl,
                        SharePercent = a.SharePercent
                    };
                }).ToList(),
                Months = daily
                    .GroupBy(d => (d.Date.Year, d.Date.Month))
                    .OrderBy(g => g.Key)
                    .Select(g => new ReportMonthDto
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        Days = g.Count(),
                        TotalKwh = ConsumptionMath.Kwh(g.Sum(d => d.TotalKwh)),
                        CostTl = ConsumptionMath.Tl(g.Sum(d => d.TotalCostTl)),
                        GoalKwh = goals.GetValueOrDefault(g.Key)?.TargetKwh,
                        GoalCostTl = goals.GetValueOrDefault(g.Key)?.TargetCostTl
                    }).ToList(),
                Recommendations = recommendations.Select(r => new ReportRecommendationDto
                {
                    RecType = r.RecType,
                    Status = r.Status,
                    Message = r.Message,
                    EstSavingKwh = r.EstSavingKwh,
                    EstSavingTl = r.EstSavingTl
                }).ToList()
            };
        }

        public async Task<(byte[] Content, string FileName)> GetPdfAsync(int houseId, ReportQuery query, CancellationToken cancellationToken = default)
        {
            var report = await GetAsync(houseId, query, cancellationToken);
            var slug = Regex.Replace(report.HouseName.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            var fileName = $"energy-report-{(slug.Length > 0 ? slug : $"house-{houseId}")}-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.pdf";
            return (_pdfRenderer.Render(report), fileName);
        }
    }
}
