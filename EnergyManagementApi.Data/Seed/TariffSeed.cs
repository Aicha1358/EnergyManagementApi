using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data.Seed
{
    public static class TariffSeed
    {
        public const int SingleRateTariffId = 1;
        public const int ThreeRateTariffId = 2;

        // NOTE: Sample unit prices (TL/kWh) for development only. Replace with the current official tariff prices.
        private const decimal SingleRatePrice = 2.6000m;
        private const decimal DayPrice = 2.5500m;
        private const decimal PeakPrice = 3.9000m;
        private const decimal NightPrice = 1.5500m;

        public static void Seed(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Tariff>().HasData(
                new Tariff { TariffId = SingleRateTariffId, TariffName = "Single-rate", Description = "Same price for every hour of the day" },
                new Tariff { TariffId = ThreeRateTariffId, TariffName = "Three-rate", Description = "Day, peak and night prices" });

            // The single-rate tariff is one row from hour 0 to hour 24.
            // The night period wraps around midnight (22 -> 6); services must handle StartHour > EndHour.
            modelBuilder.Entity<TariffRate>().HasData(
                new TariffRate { RateId = 1, TariffId = SingleRateTariffId, PeriodName = "All day", StartHour = 0, EndHour = 24, PricePerKwh = SingleRatePrice },
                new TariffRate { RateId = 2, TariffId = ThreeRateTariffId, PeriodName = "Day", StartHour = 6, EndHour = 17, PricePerKwh = DayPrice },
                new TariffRate { RateId = 3, TariffId = ThreeRateTariffId, PeriodName = "Peak", StartHour = 17, EndHour = 22, PricePerKwh = PeakPrice },
                new TariffRate { RateId = 4, TariffId = ThreeRateTariffId, PeriodName = "Night", StartHour = 22, EndHour = 6, PricePerKwh = NightPrice });
        }
    }
}
