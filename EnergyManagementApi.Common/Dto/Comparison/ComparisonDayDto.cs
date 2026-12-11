namespace EnergyManagementApi.Common.Dto.Comparison
{
    /// <summary>One point on the shared chart: the same day of the month in both months (null where a month has no data).</summary>
    public class ComparisonDayDto
    {
        public int Day { get; set; }
        public decimal? CurrentKwh { get; set; }
        public decimal? CurrentCostTl { get; set; }
        public decimal? PreviousKwh { get; set; }
        public decimal? PreviousCostTl { get; set; }
    }
}
