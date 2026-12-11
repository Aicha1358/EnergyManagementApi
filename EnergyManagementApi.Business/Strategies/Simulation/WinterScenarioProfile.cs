using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>Cold days: temperature is capped at 3 °C, so heaters run more and air conditioners stay off.</summary>
    public class WinterScenarioProfile : NormalScenarioProfile
    {
        public override ScenarioType Scenario => ScenarioType.Winter;
        public override double AdjustTemperature(double temperatureC) => Math.Min(temperatureC, 6.0) - 3.0;
    }
}
