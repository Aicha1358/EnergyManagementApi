using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Analysis
{
    /// <summary>Hourly use of one appliance over the analysis window, by hour of the day (0-23).</summary>
    public class ApplianceUsage
    {
        public Device Device { get; init; } = null!;

        /// <summary>The outlet it used most, so the recommendation shows on that room in the heat map.</summary>
        public int OutletId { get; init; }
        public decimal[] TotalKwhByHour { get; init; } = new decimal[24];
        public decimal[] StandbyKwhByHour { get; init; } = new decimal[24];
        public decimal TotalKwh => TotalKwhByHour.Sum();
        public decimal StandbyKwh => StandbyKwhByHour.Sum();
    }

    public record TariffPrices(Tariff Tariff, decimal[] HourlyPrices);

    /// <summary>A house's hourly use over an analysis window, shared by recommendations and What If. Window totals are scaled to a 30-day month by <see cref="MonthFactor"/>.</summary>
    public class HouseUsageProfile
    {
        public const int MonthDays = 30;

        public House House { get; init; } = null!;
        public int WindowDays { get; init; }
        public decimal MonthFactor => (decimal)MonthDays / WindowDays;

        public IReadOnlyList<ApplianceUsage> Appliances { get; init; } = Array.Empty<ApplianceUsage>();

        /// <summary>The whole house (unidentified loads included) by hour of the day.</summary>
        public decimal[] HouseKwhByHour { get; init; } = new decimal[24];

        public TariffPrices CurrentTariff { get; init; } = null!;
        public IReadOnlyList<TariffPrices> AllTariffs { get; init; } = Array.Empty<TariffPrices>();

        public decimal Cost(decimal[] kwhByHour, decimal[] prices)
        {
            var total = 0m;
            for (var h = 0; h < 24; h++)
            {
                total += kwhByHour[h] * prices[h];
            }
            return total;
        }
    }
}
