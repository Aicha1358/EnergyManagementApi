using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Simulation
{
    public interface IScenarioProfileFactory
    {
        IScenarioProfile Get(ScenarioType scenario);
    }

    /// <summary>Picks the registered scenario strategy; every <see cref="IScenarioProfile"/> in DI is available.</summary>
    public class ScenarioProfileFactory : IScenarioProfileFactory
    {
        private readonly IReadOnlyDictionary<ScenarioType, IScenarioProfile> _profiles;

        public ScenarioProfileFactory(IEnumerable<IScenarioProfile> profiles)
        {
            _profiles = profiles.ToDictionary(p => p.Scenario);
        }

        public IScenarioProfile Get(ScenarioType scenario)
            => _profiles.TryGetValue(scenario, out var profile)
                ? profile
                : throw new InvalidOperationException($"No simulation profile is registered for scenario '{scenario}'.");
    }
}
