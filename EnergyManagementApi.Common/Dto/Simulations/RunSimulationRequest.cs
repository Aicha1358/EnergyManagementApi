using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Simulations
{
    public class RunSimulationRequest
    {
        public int HouseId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public ScenarioType Scenario { get; set; } = ScenarioType.Normal;

        /// <summary>Adds occasional loads of unknown appliances on empty free outlets (stored with no device).</summary>
        public bool IncludeUnidentifiedLoads { get; set; } = true;
    }
}
