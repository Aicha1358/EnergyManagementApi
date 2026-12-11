namespace EnergyManagementApi.Common.Dto.Goals
{
    /// <summary>A monthly goal in kWh, TL or both. Any day of the month may be given; it is stored as the 1st.</summary>
    public class SaveGoalRequest
    {
        public DateOnly GoalMonth { get; set; }
        public decimal? TargetKwh { get; set; }
        public decimal? TargetCostTl { get; set; }
        public bool AlertAt80 { get; set; } = true;
        public bool AlertOnExceed { get; set; } = true;
        public bool AlertUnidentified { get; set; } = true;
    }
}
