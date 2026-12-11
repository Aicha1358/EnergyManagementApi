using System.Globalization;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>
    /// Shiftable appliances (washing machine, dishwasher...) running in the tariff's most expensive hours
    /// (17:00-22:00 in the three-rate tariff) should run in its cheapest hours (night, 22:00-06:00).
    /// Saves money, not energy. Nothing to gain on a single-rate tariff.
    /// </summary>
    public class TimeShiftingRule : IRecommendationRule
    {
        public const decimal MinMonthlySavingTl = 5m;

        public RecommendationType Type => RecommendationType.TimeShifting;

        public IEnumerable<RecommendationCandidate> Evaluate(RecommendationContext context)
        {
            var prices = context.CurrentTariff.HourlyPrices;
            var peakPrice = prices.Max();
            var cheapestPrice = prices.Min();
            if (peakPrice <= cheapestPrice)
            {
                yield break;
            }

            var peakHours = Enumerable.Range(0, 24).Where(h => prices[h] == peakPrice).ToList();
            var cheapHours = Enumerable.Range(0, 24).Where(h => prices[h] == cheapestPrice).ToList();

            foreach (var usage in context.Appliances.Where(a => a.Device.IsShiftable && a.Device.IsActive))
            {
                var peakKwh = peakHours.Sum(h => usage.TotalKwhByHour[h] - usage.StandbyKwhByHour[h]) * context.MonthFactor;
                var savingTl = peakKwh * (peakPrice - cheapestPrice);
                if (savingTl < MinMonthlySavingTl)
                {
                    continue;
                }

                var message = string.Format(CultureInfo.InvariantCulture,
                    "{0} uses {1:0.#} kWh a month in peak hours ({2}). Running it in night hours ({3}) would save about {4:0} TL a month.",
                    usage.Device.DeviceName, peakKwh, HourRange(peakHours), HourRange(cheapHours), savingTl);
                yield return new RecommendationCandidate(Type, usage.Device.DeviceId, usage.OutletId, message, 0m, savingTl);
            }
        }

        /// <summary>Hours as a clock range, e.g. 17,18,...,21 -> "17:00-22:00" and 22,23,0,...,5 -> "22:00-06:00".</summary>
        public static string HourRange(IReadOnlyList<int> hours)
        {
            var set = hours.ToHashSet();
            var start = hours.FirstOrDefault(h => !set.Contains((h + 23) % 24));
            var end = start;
            while (set.Contains(end % 24) && end - start < 24)
            {
                end++;
            }
            return $"{start:00}:00-{end % 24:00}:00";
        }
    }
}
