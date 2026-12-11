using EnergyManagementApi.Business.Analysis;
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

        public IEnumerable<RecommendationCandidate> Evaluate(HouseUsageProfile context)
        {
            var shifting = new LoadShifting(context, context.CurrentTariff.HourlyPrices);
            foreach (var saving in shifting.Savings)
            {
                var savingTl = saving.SavingTl * context.MonthFactor;
                if (savingTl < MinMonthlySavingTl)
                {
                    continue;
                }

                var message = string.Format(CultureInfo.InvariantCulture,
                    "{0} uses {1:0.#} kWh a month in peak hours ({2}). Running it in night hours ({3}) would save about {4:0} TL a month.",
                    saving.Usage.Device.DeviceName, saving.PeakKwh * context.MonthFactor,
                    LoadShifting.HourRange(shifting.PeakHours), LoadShifting.HourRange(shifting.CheapHours), savingTl);
                yield return new RecommendationCandidate(Type, saving.Usage.Device.DeviceId, saving.Usage.OutletId, message, 0m, savingTl);
            }
        }
    }
}
