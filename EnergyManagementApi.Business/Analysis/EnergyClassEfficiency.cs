namespace EnergyManagementApi.Business.Analysis
{
    /// <summary>
    /// Approximate energy use of each EU label class relative to A+++ (each step about 20-25% more).
    /// Used to estimate what replacing an appliance by an A+++ model saves.
    /// </summary>
    public static class EnergyClassEfficiency
    {
        public const string BestClass = "A+++";

        private static readonly Dictionary<string, decimal> RelativeUse = new()
        {
            ["A+++"] = 1.00m, ["A++"] = 1.30m, ["A+"] = 1.60m, ["A"] = 1.90m, ["B"] = 2.30m,
            ["C"] = 2.70m, ["D"] = 3.10m, ["E"] = 3.50m, ["F"] = 3.90m, ["G"] = 4.30m
        };

        /// <summary>Share of active use an A+++ model would not need (0 when the class is unknown or already A+++).</summary>
        public static decimal SavingShareToBest(string? energyClass)
            => energyClass is not null && RelativeUse.TryGetValue(energyClass, out var relative) ? 1 - 1 / relative : 0m;

        public static bool IsKnown(string? energyClass) => energyClass is not null && RelativeUse.ContainsKey(energyClass);
    }
}
