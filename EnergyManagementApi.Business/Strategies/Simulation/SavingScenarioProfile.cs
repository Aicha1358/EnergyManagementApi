using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>
    /// Saving habits: 15% less discretionary use, entertainment and computers unplugged instead of standby,
    /// and shiftable appliances (washing machine, dishwasher...) run at night tariff hours.
    /// </summary>
    public class SavingScenarioProfile : NormalScenarioProfile
    {
        public override ScenarioType Scenario => ScenarioType.Saving;

        public override double UsageFactor(UsageProfile profile) => profile switch
        {
            UsageProfile.Continuous or UsageProfile.Refrigeration => 1.0,
            UsageProfile.Cooking => 1.0,
            _ => 0.85
        };

        public override bool KeepsStandby(UsageProfile profile)
            => profile is not (UsageProfile.Entertainment or UsageProfile.Computing);

        public override bool ShiftsToNight => true;
    }
}
