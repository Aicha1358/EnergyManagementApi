using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Settings;
using Microsoft.Extensions.Options;

namespace EnergyManagementApi.Business.Concrete
{
    public class OpenMeteoClient : IOpenMeteoClient
    {
        private const string DailyFields = "temperature_2m_mean,temperature_2m_min,temperature_2m_max";

        private readonly HttpClient _httpClient;
        private readonly OpenMeteoOptions _options;

        public OpenMeteoClient(HttpClient httpClient, IOptions<OpenMeteoOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<GeoLocation?> FindCityAsync(string city, CancellationToken cancellationToken = default)
        {
            var url = $"{_options.GeocodingBaseUrl}search?name={Uri.EscapeDataString(city)}&count=1&language=en&format=json";
            var response = await _httpClient.GetFromJsonAsync<GeocodingResponse>(url, cancellationToken);
            var first = response?.Results?.FirstOrDefault();
            return first is null ? null : new GeoLocation(first.Latitude, first.Longitude);
        }

        public Task<IReadOnlyList<DailyTemperature>> GetHistoricalAsync(GeoLocation location, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => GetDailyAsync(_options.ArchiveBaseUrl + "archive", location, from, to, cancellationToken);

        public Task<IReadOnlyList<DailyTemperature>> GetForecastAsync(GeoLocation location, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => GetDailyAsync(_options.ForecastBaseUrl + "forecast", location, from, to, cancellationToken);

        private async Task<IReadOnlyList<DailyTemperature>> GetDailyAsync(string endpoint, GeoLocation location, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var url = string.Create(CultureInfo.InvariantCulture,
                $"{endpoint}?latitude={location.Latitude:0.####}&longitude={location.Longitude:0.####}&start_date={from:yyyy-MM-dd}&end_date={to:yyyy-MM-dd}&daily={DailyFields}&timezone=auto");
            var response = await _httpClient.GetFromJsonAsync<DailyResponse>(url, cancellationToken);
            var daily = response?.Daily;
            if (daily?.Time is null)
            {
                return Array.Empty<DailyTemperature>();
            }

            var result = new List<DailyTemperature>();
            for (var i = 0; i < daily.Time.Count; i++)
            {
                var mean = At(daily.Mean, i);
                var min = At(daily.Min, i);
                var max = At(daily.Max, i);
                if (mean is null && (min is null || max is null))
                {
                    continue;
                }
                var avg = mean ?? (min!.Value + max!.Value) / 2;
                result.Add(new DailyTemperature(
                    DateOnly.ParseExact(daily.Time[i], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Math.Round((decimal)avg, 2), Math.Round((decimal)(min ?? avg), 2), Math.Round((decimal)(max ?? avg), 2)));
            }
            return result;
        }

        private static double? At(List<double?>? values, int index) => values is not null && index < values.Count ? values[index] : null;

        private class GeocodingResponse
        {
            [JsonPropertyName("results")] public List<GeocodingResult>? Results { get; set; }
        }

        private class GeocodingResult
        {
            [JsonPropertyName("latitude")] public double Latitude { get; set; }
            [JsonPropertyName("longitude")] public double Longitude { get; set; }
        }

        private class DailyResponse
        {
            [JsonPropertyName("daily")] public DailyValues? Daily { get; set; }
        }

        private class DailyValues
        {
            [JsonPropertyName("time")] public List<string>? Time { get; set; }
            [JsonPropertyName("temperature_2m_mean")] public List<double?>? Mean { get; set; }
            [JsonPropertyName("temperature_2m_min")] public List<double?>? Min { get; set; }
            [JsonPropertyName("temperature_2m_max")] public List<double?>? Max { get; set; }
        }
    }
}
