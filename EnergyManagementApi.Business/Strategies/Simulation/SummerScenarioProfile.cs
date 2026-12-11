using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>Hot days: temperature is at least 31 °C, so air conditioners run more and heaters stay off.</summary>
    public class SummerScenarioProfile : NormalScenarioProfile
    {
        public override ScenarioType Scenario => ScenarioType.Summer;
        public override double AdjustTemperature(double temperatureC) => Math.Max(temperatureC, 28.0) + 3.0;
    }
}
