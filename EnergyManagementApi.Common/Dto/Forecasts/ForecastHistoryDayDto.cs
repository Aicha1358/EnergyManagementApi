namespace EnergyManagementApi.Common.Dto.Forecasts
{
    /// <summary>A measured day before the forecast date, so the chart can show recent actual use.</summary>
    public class ForecastHistoryDayDto
    {
        public DateOnly Date { get; set; }
        public decimal ActualKwh { get; set; }
        public decimal TemperatureC { get; set; }
    }
}
