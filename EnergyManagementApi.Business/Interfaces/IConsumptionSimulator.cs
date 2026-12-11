using EnergyManagementApi.Business.Strategies.Simulation;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Interfaces
{
    /// <summary>An active appliance and the outlet it is plugged into.</summary>
    public record PlacedDevice(Device Device, int OutletId);

    public class SimulationInput
    {
        public int SimulationId { get; init; }
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
        public IScenarioProfile Scenario { get; init; } = null!;
        public IReadOnlyList<PlacedDevice> Devices { get; init; } = Array.Empty<PlacedDevice>();

        /// <summary>Free outlets with nothing plugged in; unknown appliances may appear on them.</summary>
        public IReadOnlyList<int> EmptyFreeOutletIds { get; init; } = Array.Empty<int>();
        public bool IncludeUnidentifiedLoads { get; init; }

        /// <summary>Price (TL/kWh) of each hour 0-23.</summary>
        public decimal[] HourlyPrices { get; init; } = Array.Empty<decimal>();
        public IReadOnlyDictionary<DateOnly, DayTemperature> Temperatures { get; init; } = new Dictionary<DateOnly, DayTemperature>();

        /// <summary>The house's main heating; electric heaters are only a supplement when it is gas, central or a stove.</summary>
        public HeatingType HouseHeating { get; init; }
    }

    /// <summary>
    /// Produces hourly readings (one per outlet, appliance and hour) for a period. Pure computation with a
    /// seeded random generator: the same input always gives the same readings.
    /// </summary>
    public interface IConsumptionSimulator
    {
        IReadOnlyList<EnergyReading> Simulate(SimulationInput input);
    }
}
