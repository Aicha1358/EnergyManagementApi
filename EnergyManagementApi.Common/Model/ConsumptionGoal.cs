namespace EnergyManagementApi.Common.Model
{
    public class ConsumptionGoal
    {
        public int GoalId { get; set; }
        public int HouseId { get; set; }
        public DateOnly GoalMonth { get; set; }
        public decimal? TargetKwh { get; set; }
        public decimal? TargetCostTl { get; set; }
        public bool AlertAt80 { get; set; } = true;
        public bool AlertOnExceed { get; set; } = true;
        public bool AlertUnidentified { get; set; } = true;

        public House? House { get; set; }
    }
}
