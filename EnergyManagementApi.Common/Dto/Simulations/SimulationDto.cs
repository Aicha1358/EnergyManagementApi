using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Simulations
{
    public class SimulationDto
    {
        public int SimulationId { get; set; }
        public int HouseId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public ScenarioType Scenario { get; set; }
        public SimulationStatus Status { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ReadingCount { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal TotalCostTl { get; set; }
    }
}
