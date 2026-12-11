using EnergyManagementApi.Common.Dto.Consumption;

namespace EnergyManagementApi.Common.Dto.Comparison
{
    /// <summary>This month (up to AsOf) against the previous month.</summary>
    public class ComparisonDto
    {
        public int HouseId { get; set; }
        public int SimulationId { get; set; }
        public DateOnly AsOf { get; set; }
        public DateOnly CurrentMonthStart { get; set; }
        public DateOnly PreviousMonthStart { get; set; }
        public bool HasPreviousMonth { get; set; }

        public decimal CurrentKwh { get; set; }
        public decimal CurrentCostTl { get; set; }

        /// <summary>The whole previous month, as far as the simulation covers it.</summary>
        public decimal? PreviousKwh { get; set; }
        public decimal? PreviousCostTl { get; set; }

        /// <summary>
        /// Days of the month present in both months. The difference compares only these days, so a month
        /// still in progress is not compared with a complete one.
        /// </summary>
        public int ComparedDays { get; set; }
        public decimal? DifferenceKwh { get; set; }
        public decimal? DifferenceTl { get; set; }
        public decimal? DifferencePercent { get; set; }

        public IReadOnlyList<ComparisonDayDto> Days { get; set; } = Array.Empty<ComparisonDayDto>();

        /// <summary>This month's appliances with the change of their average daily use.</summary>
        public IReadOnlyList<ApplianceConsumptionDto> Appliances { get; set; } = Array.Empty<ApplianceConsumptionDto>();
    }
}
