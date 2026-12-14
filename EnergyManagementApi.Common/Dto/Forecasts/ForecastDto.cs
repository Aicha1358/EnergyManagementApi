using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Forecasts
{
    public class ForecastDto
    {
        public int HouseId { get; set; }
        public int SimulationId { get; set; }

        /// <summary>The last known day; the forecast covers the 7 days after it.</summary>
        public DateOnly AsOf { get; set; }
        public ForecastMethod Method { get; set; }
        public int TrainingDays { get; set; }

        /// <summary>Regression line kWh = Intercept + Slope × °C (linear regression only).</summary>
        public decimal? Slope { get; set; }
        public decimal? Intercept { get; set; }

        /// <summary>
        /// Mean absolute percentage error of one-day-ahead forecasts over the last 30 days, each made only from
        /// the days before it. Null when there are too few days to test.
        /// </summary>
        public decimal? MapePercent { get; set; }
        public int MapeDays { get; set; }

        public IReadOnlyList<ForecastDayDto> Days { get; set; } = Array.Empty<ForecastDayDto>();

        /// <summary>Saved forecasts of the last 30 days and their actual values.</summary>
        public IReadOnlyList<TrackedForecastDto> Tracked { get; set; } = Array.Empty<TrackedForecastDto>();
        /// <summary>The last 30 days up to AsOf: measured use and the backtest prediction for each day.</summary>
        public IReadOnlyList<ForecastHistoryDayDto> History { get; set; } = Array.Empty<ForecastHistoryDayDto>();
        public decimal? TrackedMapePercent { get; set; }
    }
}
