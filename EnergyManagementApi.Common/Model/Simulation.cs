using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Simulation
    {
        public int SimulationId { get; set; }
        public int HouseId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public ScenarioType Scenario { get; set; }
        public SimulationStatus Status { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
        public User? CreatedByUser { get; set; }
        public ICollection<EnergyReading> EnergyReadings { get; set; } = new List<EnergyReading>();
    }
}
