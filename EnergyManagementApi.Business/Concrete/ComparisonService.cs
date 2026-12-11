using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Comparison;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class ComparisonService : IComparisonService
    {
        private readonly IConsumptionSourceService _sourceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Device> _deviceRepository;

        public ComparisonService(
            IConsumptionSourceService sourceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository)
        {
            _sourceService = sourceService;
            _readingRepository = readingRepository;
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _deviceRepository = deviceRepository;
        }

        public async Task<ComparisonDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var simulationId = source.Simulation.SimulationId;
            var previousMonth = source.PreviousMonth;
            var previousMonthStart = new DateOnly(source.AsOf.Year, source.AsOf.Month, 1).AddMonths(-1);

            var from = previousMonth?.From ?? source.MonthStart;
            var daily = await _readingRepository.GetDailyTotalsAsync(simulationId, from, source.AsOf, cancellationToken);
            var current = daily.Where(d => d.Date >= source.MonthStart).ToDictionary(d => d.Date.Day);
            var previous = previousMonth is null
                ? new Dictionary<int, DailyTotal>()
                : daily.Where(d => d.Date < source.MonthStart).ToDictionary(d => d.Date.Day);

            // Days covered in both months; the current month counts only up to AsOf.
            var currentDays = Enumerable.Range(source.MonthStart.Day, source.MonthDaysCovered).ToHashSet();
            var previousDays = previousMonth is { } pm
                ? Enumerable.Range(pm.From.Day, pm.To.DayNumber - pm.From.DayNumber + 1).ToHashSet()
                : new HashSet<int>();
            var commonDays = currentDays.Intersect(previousDays).ToList();

            decimal? differenceKwh = null, differenceTl = null, differencePercent = null;
            if (commonDays.Count > 0)
            {
                var currentKwh = commonDays.Sum(d => current.TryGetValue(d, out var c) ? c.TotalKwh : 0);
                var previousKwh = commonDays.Sum(d => previous.TryGetValue(d, out var p) ? p.TotalKwh : 0);
                var currentTl = commonDays.Sum(d => current.TryGetValue(d, out var c) ? c.TotalCostTl : 0);
                var previousTl = commonDays.Sum(d => previous.TryGetValue(d, out var p) ? p.TotalCostTl : 0);
                differenceKwh = ConsumptionMath.Kwh(currentKwh - previousKwh);
                differenceTl = ConsumptionMath.Tl(currentTl - previousTl);
                differencePercent = previousKwh > 0 ? Math.Round((currentKwh - previousKwh) * 100 / previousKwh, 1) : null;
            }

            var chartDays = Math.Max(source.DaysInMonth, DateTime.DaysInMonth(previousMonthStart.Year, previousMonthStart.Month));
            var days = Enumerable.Range(1, chartDays).Select(day =>
            {
                var hasCurrent = currentDays.Contains(day);
                var hasPrevious = previousDays.Contains(day);
                current.TryGetValue(day, out var c);
                previous.TryGetValue(day, out var p);
                return new ComparisonDayDto
                {
                    Day = day,
                    CurrentKwh = hasCurrent ? ConsumptionMath.Kwh(c?.TotalKwh ?? 0) : null,
                    CurrentCostTl = hasCurrent ? ConsumptionMath.Tl(c?.TotalCostTl ?? 0) : null,
                    PreviousKwh = hasPrevious ? ConsumptionMath.Kwh(p?.TotalKwh ?? 0) : null,
                    PreviousCostTl = hasPrevious ? ConsumptionMath.Tl(p?.TotalCostTl ?? 0) : null
                };
            }).ToList();

            var layout = await HouseLayoutLoader.LoadAsync(houseId, _roomRepository, _outletRepository, _deviceRepository);
            var currentConsumers = await _readingRepository.GetConsumerTotalsAsync(simulationId, source.MonthStart, source.AsOf, cancellationToken);
            var previousConsumers = previousMonth is { } range
                ? await _readingRepository.GetConsumerTotalsAsync(simulationId, range.From, range.To, cancellationToken)
                : null;

            return new ComparisonDto
            {
                HouseId = houseId,
                SimulationId = simulationId,
                AsOf = source.AsOf,
                CurrentMonthStart = source.MonthStart,
                PreviousMonthStart = previousMonth?.From ?? previousMonthStart,
                HasPreviousMonth = previousMonth is not null,
                CurrentKwh = ConsumptionMath.Kwh(current.Values.Sum(d => d.TotalKwh)),
                CurrentCostTl = ConsumptionMath.Tl(current.Values.Sum(d => d.TotalCostTl)),
                PreviousKwh = previousMonth is null ? null : ConsumptionMath.Kwh(previous.Values.Sum(d => d.TotalKwh)),
                PreviousCostTl = previousMonth is null ? null : ConsumptionMath.Tl(previous.Values.Sum(d => d.TotalCostTl)),
                ComparedDays = commonDays.Count,
                DifferenceKwh = differenceKwh,
                DifferenceTl = differenceTl,
                DifferencePercent = differencePercent,
                Days = days,
                Appliances = layout.ToAppliances(currentConsumers, source.MonthDaysCovered, previousConsumers, previousDays.Count)
            };
        }
    }
}
