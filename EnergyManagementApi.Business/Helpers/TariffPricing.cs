using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Helpers
{
    public static class TariffPricing
    {
        /// <summary>
        /// Builds the price of each hour (0-23) from a tariff's periods. A period covers [StartHour, EndHour);
        /// a period whose start is after its end wraps around midnight (e.g. night 22 -> 6).
        /// </summary>
        public static decimal[] BuildHourlyPrices(IEnumerable<TariffRate> rates)
        {
            var prices = new decimal[24];
            var assigned = new bool[24];
            foreach (var rate in rates)
            {
                for (var hour = 0; hour < 24; hour++)
                {
                    if (Covers(rate.StartHour, rate.EndHour, hour))
                    {
                        prices[hour] = rate.PricePerKwh;
                        assigned[hour] = true;
                    }
                }
            }

            var missing = Enumerable.Range(0, 24).Where(h => !assigned[h]).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException($"The tariff has no price for hours {string.Join(", ", missing)}.");
            }
            return prices;
        }

        private static bool Covers(int start, int end, int hour)
            => start <= end ? hour >= start && hour < end : hour >= start || hour < end;
    }
}
