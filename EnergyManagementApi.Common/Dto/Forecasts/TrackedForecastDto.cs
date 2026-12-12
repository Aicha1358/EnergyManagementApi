namespace EnergyManagementApi.Common.Dto.Forecasts
{
    /// <summary>A saved forecast for a day that has passed, with what was actually used.</summary>
    public class TrackedForecastDto
    {
        public DateOnly Date { get; set; }
        public decimal PredictedKwh { get; set; }
        public decimal ActualKwh { get; set; }
        public decimal? ErrorPercent { get; set; }
        /// <summary>Average temperature of the day, when known; null outside the loaded weather range.</summary>
        public decimal? TemperatureC { get; set; }
    }
}
