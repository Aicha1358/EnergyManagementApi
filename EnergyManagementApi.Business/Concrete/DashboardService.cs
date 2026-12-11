using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Dashboard;
using EnergyManagementApi.Common.Dto.Simulations;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class DashboardService : IDashboardService
    {
        private const int TopApplianceCount = 5;
        private const int WeekDays = 7;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<ConsumptionGoal> _goalRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Device> _deviceRepository;

        public DashboardService(
            IConsumptionSourceService sourceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<ConsumptionGoal> goalRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository)
        {
            _sourceService = sourceService;
            _readingRepository = readingRepository;
            _goalRepository = goalRepository;
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _deviceRepository = deviceRepository;
        }

        public async Task<DashboardDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var simulationId = source.Simulation.SimulationId;

            // One daily query covers the week and the month charts.
            var weekStart = source.AsOf.AddDays(-(WeekDays - 1));
            var from = weekStart < source.MonthStart ? weekStart : source.MonthStart;
            var days = (await _readingRepository.GetDailyTotalsAsync(simulationId, from, source.AsOf, cancellationToken))
                .ToDictionary(d => d.Date);

            var week = DailySeries(days, Later(weekStart, source.Simulation.StartDate), source.AsOf);
            var month = DailySeries(days, source.MonthStart, source.AsOf);
            var monthTotals = days.Values.Where(d => d.Date >= source.MonthStart).ToList();
            var monthKwh = monthTotals.Sum(d => d.TotalKwh);
            var monthCost = monthTotals.Sum(d => d.TotalCostTl);
            var monthStandby = monthTotals.Sum(d => d.StandbyKwh);

            // Projection uses the days covered so far; a month covered to its end is the actual bill.
            var monthComplete = source.MonthDaysCovered == source.DaysInMonth;
            var estimatedBill = monthComplete || source.MonthDaysCovered == 0
                ? monthCost
                : monthCost / source.MonthDaysCovered * source.DaysInMonth;

            var layout = await HouseLayoutLoader.LoadAsync(houseId, _roomRepository, _outletRepository, _deviceRepository);
            var consumers = await _readingRepository.GetConsumerTotalsAsync(simulationId, source.MonthStart, source.AsOf, cancellationToken);
            var monthly = await _readingRepository.GetMonthlyTotalsAsync(simulationId, cancellationToken);
            days.TryGetValue(source.AsOf, out var today);

            return new DashboardDto
            {
                HouseId = houseId,
                SimulationId = simulationId,
                Scenario = source.Simulation.Scenario,
                AsOf = source.AsOf,
                MonthStart = source.MonthStart,
                TodayKwh = ConsumptionMath.Kwh(today?.TotalKwh ?? 0),
                TodayCostTl = ConsumptionMath.Tl(today?.TotalCostTl ?? 0),
                WeekKwh = ConsumptionMath.Kwh(week.Sum(d => d.TotalKwh)),
                WeekCostTl = ConsumptionMath.Tl(week.Sum(d => d.TotalCostTl)),
                MonthKwh = ConsumptionMath.Kwh(monthKwh),
                MonthCostTl = ConsumptionMath.Tl(monthCost),
                EstimatedBillTl = ConsumptionMath.Tl(estimatedBill),
                IsBillEstimated = !monthComplete,
                MonthStandbyKwh = ConsumptionMath.Kwh(monthStandby),
                StandbySharePercent = ConsumptionMath.Percent(monthStandby, monthKwh),
                Goal = await GetGoalProgressAsync(source, monthKwh, monthCost),
                Week = week,
                MonthDays = month,
                Months = monthly.Select(m => new MonthlyConsumptionDto
                {
                    Year = m.Year, Month = m.Month, DaysCovered = m.DaysCovered,
                    TotalKwh = ConsumptionMath.Kwh(m.TotalKwh), TotalCostTl = ConsumptionMath.Tl(m.TotalCostTl)
                }).ToList(),
                TopAppliances = layout.ToAppliances(consumers, source.MonthDaysCovered).Take(TopApplianceCount).ToList()
            };
        }

        private async Task<GoalProgressDto?> GetGoalProgressAsync(ConsumptionSource source, decimal monthKwh, decimal monthCost)
        {
            var goalMonth = new DateOnly(source.AsOf.Year, source.AsOf.Month, 1);
            var houseId = source.House.HouseId;
            var goal = await _goalRepository.GetFirstOrDefaultAsync(p => p.HouseId == houseId && p.GoalMonth == goalMonth);
            if (goal is null)
            {
                return null;
            }

            var pace = source.MonthDaysCovered == 0 ? 0 : (decimal)source.DaysInMonth / source.MonthDaysCovered;
            return new GoalProgressDto
            {
                GoalId = goal.GoalId,
                TargetKwh = goal.TargetKwh,
                TargetCostTl = goal.TargetCostTl,
                KwhUsedPercent = goal.TargetKwh is > 0 ? ConsumptionMath.Percent(monthKwh, goal.TargetKwh.Value) : null,
                CostUsedPercent = goal.TargetCostTl is > 0 ? ConsumptionMath.Percent(monthCost, goal.TargetCostTl.Value) : null,
                KwhProjectedPercent = goal.TargetKwh is > 0 ? ConsumptionMath.Percent(monthKwh * pace, goal.TargetKwh.Value) : null,
                CostProjectedPercent = goal.TargetCostTl is > 0 ? ConsumptionMath.Percent(monthCost * pace, goal.TargetCostTl.Value) : null
            };
        }

        /// <summary>Every day of the range, with zero for days without readings, so charts have no gaps.</summary>
        private static IReadOnlyList<DailyConsumptionDto> DailySeries(IReadOnlyDictionary<DateOnly, DailyTotal> days, DateOnly from, DateOnly to)
        {
            var series = new List<DailyConsumptionDto>();
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                days.TryGetValue(d, out var day);
                series.Add(new DailyConsumptionDto
                {
                    Date = d,
                    TotalKwh = ConsumptionMath.Kwh(day?.TotalKwh ?? 0),
                    TotalCostTl = ConsumptionMath.Tl(day?.TotalCostTl ?? 0)
                });
            }
            return series;
        }

        private static DateOnly Later(DateOnly a, DateOnly b) => a > b ? a : b;
    }
}
