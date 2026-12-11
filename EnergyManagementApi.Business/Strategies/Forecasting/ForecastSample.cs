namespace EnergyManagementApi.Business.Strategies.Forecasting
{
    /// <summary>One past day: its mean temperature and how much the house used.</summary>
    public record ForecastSample(DateOnly Date, double TemperatureC, double Kwh);
}
