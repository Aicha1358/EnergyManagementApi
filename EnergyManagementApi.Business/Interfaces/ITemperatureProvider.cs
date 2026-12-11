namespace EnergyManagementApi.Business.Interfaces
{
    public enum TemperatureSource
    {
        Observed,
        Forecast,
        Seasonal
    }

    public record DayTemperature(double AvgTempC, TemperatureSource Source);

    /// <summary>Daily mean temperature of a city for each date, whatever source is available.</summary>
    public interface ITemperatureProvider
    {
        Task<IReadOnlyDictionary<DateOnly, DayTemperature>> GetDailyTemperaturesAsync(string city, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
