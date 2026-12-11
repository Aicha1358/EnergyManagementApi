namespace EnergyManagementApi.Common.Settings
{
    public class OpenMeteoOptions
    {
        public string GeocodingBaseUrl { get; set; } = "https://geocoding-api.open-meteo.com/v1/";
        public string ForecastBaseUrl { get; set; } = "https://api.open-meteo.com/v1/";
        public string ArchiveBaseUrl { get; set; } = "https://archive-api.open-meteo.com/v1/";
        public int TimeoutSeconds { get; set; } = 10;
    }
}
