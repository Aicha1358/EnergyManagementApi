namespace EnergyManagementApi.Common.Dto.Goals
{
    public class GoalDto
    {
        public int GoalId { get; set; }
        public int HouseId { get; set; }
        public DateOnly GoalMonth { get; set; }
        public decimal? TargetKwh { get; set; }
        public decimal? TargetCostTl { get; set; }
        public bool AlertAt80 { get; set; }
        public bool AlertOnExceed { get; set; }
        public bool AlertUnidentified { get; set; }
    }
}
