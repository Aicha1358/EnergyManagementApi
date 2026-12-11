namespace EnergyManagementApi.Common.Dto.Forecasts
{
    public class ForecastDayDto
    {
        public DateOnly Date { get; set; }
        public decimal TemperatureC { get; set; }

        /// <summary>Observed, Forecast (Open-Meteo) or Seasonal (fallback curve).</summary>
        public string TemperatureSource { get; set; } = string.Empty;
        public decimal PredictedKwh { get; set; }
        public decimal PredictedCostTl { get; set; }
    }
}
