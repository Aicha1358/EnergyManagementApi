using EnergyManagementApi.Business.Analysis;
using System.Globalization;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>
    /// Appliances with a low energy class (A or worse) should be replaced by an A+++ model. Each class step is
    /// assumed to use about 20-25% more than the one above it, so the saving is the share of today's active
    /// use that an A+++ model would not need.
    /// </summary>
    public class ApplianceReplacementRule : IRecommendationRule
    {
        public const string TargetClass = EnergyClassEfficiency.BestClass;
        public const decimal MinMonthlySavingKwh = 3m;

        // A+ and better count as efficient enough.
        private static readonly HashSet<string> Efficient = new() { "A+++", "A++", "A+" };

        public RecommendationType Type => RecommendationType.ApplianceReplacement;

        public IEnumerable<RecommendationCandidate> Evaluate(HouseUsageProfile context)
        {
            foreach (var usage in context.Appliances.Where(a => a.Device.IsActive))
            {
                var energyClass = usage.Device.EnergyClass;
                if (energyClass is null || Efficient.Contains(energyClass) || !EnergyClassEfficiency.IsKnown(energyClass))
                {
                    continue;
                }

                var share = EnergyClassEfficiency.SavingShareToBest(energyClass);
                var activeByHour = Enumerable.Range(0, 24).Select(h => usage.TotalKwhByHour[h] - usage.StandbyKwhByHour[h]).ToArray();
                var savingKwh = activeByHour.Sum() * share * context.MonthFactor;
                if (savingKwh < MinMonthlySavingKwh)
                {
                    continue;
                }
                var savingTl = context.Cost(activeByHour, context.CurrentTariff.HourlyPrices) * share * context.MonthFactor;

                var message = string.Format(CultureInfo.InvariantCulture,
                    "{0} is energy class {1}. An {2} model would use about {3:0}% less: {4:0.#} kWh and {5:0} TL a month.",
                    usage.Device.DeviceName, energyClass, TargetClass, share * 100, savingKwh, savingTl);
                yield return new RecommendationCandidate(Type, usage.Device.DeviceId, usage.OutletId, message, savingKwh, savingTl);
            }
        }
    }
}
