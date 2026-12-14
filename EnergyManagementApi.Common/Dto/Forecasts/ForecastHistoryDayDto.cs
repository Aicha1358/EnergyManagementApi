namespace EnergyManagementApi.Common.Dto.Forecasts
{
    /// <summary>A day before the forecast date: what was used, and what the model would have predicted from the days before it.</summary>
    public class ForecastHistoryDayDto
    {
        public DateOnly Date { get; set; }
        public decimal ActualKwh { get; set; }
        /// <summary>Backtest prediction made only from earlier days; null when there were too few earlier days.</summary>
        public decimal? PredictedKwh { get; set; }
        public decimal TemperatureC { get; set; }
    }
}
