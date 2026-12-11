namespace EnergyManagementApi.Business.Interfaces
{
    public record DailyTemperature(DateOnly Date, decimal AvgTempC, decimal MinTempC, decimal MaxTempC);

    public record GeoLocation(double Latitude, double Longitude);

    /// <summary>Thin wrapper over the free Open-Meteo APIs (no key needed).</summary>
    public interface IOpenMeteoClient
    {
        Task<GeoLocation?> FindCityAsync(string city, CancellationToken cancellationToken = default);

        /// <summary>Observed daily temperatures (archive, available a few days after the date).</summary>
        Task<IReadOnlyList<DailyTemperature>> GetHistoricalAsync(GeoLocation location, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

        /// <summary>Recent and forecast daily temperatures (about 3 months back to 16 days ahead).</summary>
        Task<IReadOnlyList<DailyTemperature>> GetForecastAsync(GeoLocation location, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
