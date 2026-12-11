using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>Nobody at home: only always-on appliances run, heating stays at frost protection.</summary>
    public class HolidayScenarioProfile : NormalScenarioProfile
    {
        public override ScenarioType Scenario => ScenarioType.Holiday;

        public override double UsageFactor(UsageProfile profile) => profile switch
        {
            UsageProfile.Continuous or UsageProfile.Refrigeration => 1.0,
            UsageProfile.Heating => 0.2,
            UsageProfile.WaterHeating => 0.1,
            UsageProfile.Cooling => 0.0,
            _ => 0.05
        };
    }
}
