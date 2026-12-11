using EnergyManagementApi.Business.Analysis;
using System.Globalization;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>
    /// Compares tariffs by the lowest bill each allows: today's use, plus moving shiftable appliances to that
    /// tariff's cheapest hours where this helps. Switching is recommended only when another tariff beats the
    /// current one even after the current one is used at its best, so it never contradicts time shifting.
    /// </summary>
    public class TariffChangeRule : IRecommendationRule
    {
        public const decimal MinMonthlySavingTl = 5m;
        public const decimal MinSavingShare = 0.02m;

        public RecommendationType Type => RecommendationType.TariffChange;

        public IEnumerable<RecommendationCandidate> Evaluate(HouseUsageProfile context)
        {
            var options = context.AllTariffs.Select(t =>
            {
                var bill = context.Cost(context.HouseKwhByHour, t.HourlyPrices) * context.MonthFactor;
                var shifting = new LoadShifting(context, t.HourlyPrices);
                return new TariffOption(t, bill, bill - shifting.TotalSavingTl * context.MonthFactor, shifting);
            }).ToList();

            var current = options.First(o => o.Prices.Tariff.TariffId == context.CurrentTariff.Tariff.TariffId);
            var best = options
                .Where(o => o != current)
                .OrderBy(o => o.BestBill)
                .FirstOrDefault();
            if (best is null)
            {
                yield break;
            }

            // Measured against what the current tariff can already reach, not against today's bill.
            var advantage = current.BestBill - best.BestBill;
            if (advantage < MinMonthlySavingTl || advantage < current.BestBill * MinSavingShare)
            {
                yield break;
            }

            var needsShifting = best.BestBill < best.Bill - 0.005m;
            var shiftedNames = string.Join(" and ", best.Shifting.Savings.Select(s => s.Usage.Device.DeviceName.ToLowerInvariant()));
            var saving = current.Bill - best.BestBill;

            var message = needsShifting
                ? string.Format(CultureInfo.InvariantCulture,
                    "Switching to the {0} tariff and running the {1} in its cheapest hours ({2}) would cost about {3:0} TL a month instead of {4:0} TL today, saving about {5:0} TL.",
                    best.Prices.Tariff.TariffName, shiftedNames, LoadShifting.HourRange(best.Shifting.CheapHours), best.BestBill, current.Bill, saving)
                : string.Format(CultureInfo.InvariantCulture,
                    "With your usage the {0} tariff would cost about {1:0} TL a month instead of {2:0} TL on the {3} tariff, saving about {4:0} TL. This beats what moving appliances to cheaper hours on your current tariff can reach.",
                    best.Prices.Tariff.TariffName, best.BestBill, current.Bill, context.CurrentTariff.Tariff.TariffName, saving);
            yield return new RecommendationCandidate(Type, null, null, message, 0m, saving);
        }

        /// <summary>Monthly bill with today's use, and the lowest bill reachable by shifting appliances.</summary>
        private sealed record TariffOption(TariffPrices Prices, decimal Bill, decimal BestBill, LoadShifting Shifting);
    }
}
