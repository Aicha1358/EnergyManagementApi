using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>
    /// One simulation scenario (Strategy pattern). The simulator asks the profile how a scenario changes
    /// temperature, usage, standby and timing; adding a scenario means adding a class, not editing the simulator.
    /// </summary>
    public interface IScenarioProfile
    {
        ScenarioType Scenario { get; }

        /// <summary>Daily mean outdoor temperature (°C) the appliances react to.</summary>
        double AdjustTemperature(double temperatureC);

        /// <summary>Multiplier on the appliance's usual daily hours.</summary>
        double UsageFactor(UsageProfile profile);

        /// <summary>False when the scenario assumes the appliance is unplugged instead of left on standby.</summary>
        bool KeepsStandby(UsageProfile profile);

        /// <summary>True when shiftable appliances are moved to the night tariff hours.</summary>
        bool ShiftsToNight { get; }
    }
}
