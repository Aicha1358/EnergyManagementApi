using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>Everyday use with the real (or seasonal) temperature of each date.</summary>
    public class NormalScenarioProfile : IScenarioProfile
    {
        public virtual ScenarioType Scenario => ScenarioType.Normal;
        public virtual double AdjustTemperature(double temperatureC) => temperatureC;
        public virtual double UsageFactor(UsageProfile profile) => 1.0;
        public virtual bool KeepsStandby(UsageProfile profile) => true;
        public virtual bool ShiftsToNight => false;
    }
}
