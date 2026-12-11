using System.Globalization;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>Prices the house's hourly use with every tariff and recommends the cheapest when it clearly saves.</summary>
    public class TariffChangeRule : IRecommendationRule
    {
        public const decimal MinMonthlySavingTl = 5m;
        public const decimal MinSavingShare = 0.02m;

        public RecommendationType Type => RecommendationType.TariffChange;

        public IEnumerable<RecommendationCandidate> Evaluate(RecommendationContext context)
        {
            var currentBill = context.Cost(context.HouseKwhByHour, context.CurrentTariff.HourlyPrices) * context.MonthFactor;
            var best = context.AllTariffs
                .Where(t => t.Tariff.TariffId != context.CurrentTariff.Tariff.TariffId)
                .Select(t => (Tariff: t.Tariff, Bill: context.Cost(context.HouseKwhByHour, t.HourlyPrices) * context.MonthFactor))
                .OrderBy(t => t.Bill)
                .FirstOrDefault();
            if (best.Tariff is null)
            {
                yield break;
            }

            var saving = currentBill - best.Bill;
            if (saving < MinMonthlySavingTl || saving < currentBill * MinSavingShare)
            {
                yield break;
            }

            var message = string.Format(CultureInfo.InvariantCulture,
                "With your usage the {0} tariff would cost about {1:0} TL a month instead of {2:0} TL on the {3} tariff. Switching saves about {4:0} TL a month.",
                best.Tariff.TariffName, best.Bill, currentBill, context.CurrentTariff.Tariff.TariffName, saving);
            yield return new RecommendationCandidate(Type, null, null, message, 0m, saving);
        }
    }
}
