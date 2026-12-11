using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Simulations;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Dashboard
{
    public class DashboardDto
    {
        public int HouseId { get; set; }
        public int SimulationId { get; set; }
        public ScenarioType Scenario { get; set; }
        public DateOnly AsOf { get; set; }
        public DateOnly MonthStart { get; set; }

        public decimal TodayKwh { get; set; }
        public decimal TodayCostTl { get; set; }
        public decimal WeekKwh { get; set; }
        public decimal WeekCostTl { get; set; }
        public decimal MonthKwh { get; set; }
        public decimal MonthCostTl { get; set; }

        /// <summary>Bill for the whole month; projected from the days so far when the month is not complete.</summary>
        public decimal EstimatedBillTl { get; set; }
        public bool IsBillEstimated { get; set; }

        public decimal MonthStandbyKwh { get; set; }
        public decimal StandbySharePercent { get; set; }
        public GoalProgressDto? Goal { get; set; }

        /// <summary>Last 7 days ending on <see cref="AsOf"/>.</summary>
        public IReadOnlyList<DailyConsumptionDto> Week { get; set; } = Array.Empty<DailyConsumptionDto>();

        /// <summary>Each day of the current month up to <see cref="AsOf"/>.</summary>
        public IReadOnlyList<DailyConsumptionDto> MonthDays { get; set; } = Array.Empty<DailyConsumptionDto>();

        /// <summary>Monthly totals over the whole simulation.</summary>
        public IReadOnlyList<MonthlyConsumptionDto> Months { get; set; } = Array.Empty<MonthlyConsumptionDto>();

        public IReadOnlyList<ApplianceConsumptionDto> TopAppliances { get; set; } = Array.Empty<ApplianceConsumptionDto>();
    }
}
