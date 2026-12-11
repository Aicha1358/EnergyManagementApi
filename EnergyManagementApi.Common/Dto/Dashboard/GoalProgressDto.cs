namespace EnergyManagementApi.Common.Dto.Dashboard
{
    public class GoalProgressDto
    {
        public int GoalId { get; set; }
        public decimal? TargetKwh { get; set; }
        public decimal? TargetCostTl { get; set; }

        /// <summary>Share of the goal already used this month.</summary>
        public decimal? KwhUsedPercent { get; set; }
        public decimal? CostUsedPercent { get; set; }

        /// <summary>Expected share at month end if use continues at the current pace.</summary>
        public decimal? KwhProjectedPercent { get; set; }
        public decimal? CostProjectedPercent { get; set; }
    }
}
