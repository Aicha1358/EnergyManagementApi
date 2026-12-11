using EnergyManagementApi.Business.Analysis;
using System.Globalization;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Recommendations
{
    /// <summary>
    /// Appliances that use noticeable energy while switched off should be unplugged (or put on a switchable
    /// power strip). Always-on appliances such as fridges and routers are left out: they cannot be unplugged.
    /// </summary>
    public class StandbyRule : IRecommendationRule
    {
        public const decimal MinMonthlyStandbyKwh = 1m;
        private const decimal AlwaysOnDailyHours = 20m;
        private const string Refrigeration = "Refrigeration";

        public RecommendationType Type => RecommendationType.Standby;

        public IEnumerable<RecommendationCandidate> Evaluate(HouseUsageProfile context)
        {
            foreach (var usage in context.Appliances.Where(a => a.Device.IsActive))
            {
                var device = usage.Device;
                if (device.AvgDailyHours >= AlwaysOnDailyHours || device.Category?.CategoryName == Refrigeration)
                {
                    continue;
                }

                var standbyKwh = usage.StandbyKwh * context.MonthFactor;
                if (standbyKwh < MinMonthlyStandbyKwh)
                {
                    continue;
                }
                var savingTl = context.Cost(usage.StandbyKwhByHour, context.CurrentTariff.HourlyPrices) * context.MonthFactor;

                var message = string.Format(CultureInfo.InvariantCulture,
                    "{0} uses {1:0.#} kWh a month while switched off ({2:0.#} W standby). Unplugging it when not in use saves about {3:0.#} TL a month.",
                    device.DeviceName, standbyKwh, device.StandbyPowerW, savingTl);
                yield return new RecommendationCandidate(Type, device.DeviceId, usage.OutletId, message, standbyKwh, savingTl);
            }
        }
    }
}
