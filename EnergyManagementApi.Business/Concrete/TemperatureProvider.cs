using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using Microsoft.Extensions.Logging;

namespace EnergyManagementApi.Business.Concrete
{
    /// <summary>
    /// Resolves temperatures in three steps: weather_data cache, Open-Meteo (archive for past dates,
    /// forecast for recent and upcoming days), then a seasonal curve. Observed days are cached;
    /// forecasts are not, because they change. A network failure never fails a simulation.
    /// </summary>
    public class TemperatureProvider : ITemperatureProvider
    {
        // The archive lags a few days behind; the forecast API covers that gap and 16 days ahead.
        private const int ArchiveLagDays = 6;
        private const int ForecastDaysAhead = 15;

        private readonly IGenericRepository<WeatherData> _weatherRepository;
        private readonly IOpenMeteoClient _openMeteoClient;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<TemperatureProvider> _logger;

        public TemperatureProvider(
            IGenericRepository<WeatherData> weatherRepository,
            IOpenMeteoClient openMeteoClient,
            TimeProvider timeProvider,
            ILogger<TemperatureProvider> logger)
        {
            _weatherRepository = weatherRepository;
            _openMeteoClient = openMeteoClient;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<IReadOnlyDictionary<DateOnly, DayTemperature>> GetDailyTemperaturesAsync(string city, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            city = city.Trim();
            var result = new Dictionary<DateOnly, DayTemperature>();

            var cached = await _weatherRepository.GetWhere(p => p.City == city && p.RecordDate >= from && p.RecordDate <= to);
            foreach (var day in cached)
            {
                result[day.RecordDate] = new DayTemperature((double)day.AvgTempC, TemperatureSource.Observed);
            }

            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var archiveEnd = today.AddDays(-ArchiveLagDays);
            var forecastEnd = today.AddDays(ForecastDaysAhead);
            var missing = Days(from, to).Where(d => !result.ContainsKey(d)).ToList();

            if (missing.Any(d => d <= forecastEnd))
            {
                await FetchAsync(city, missing, archiveEnd, forecastEnd, today, result, cancellationToken);
            }

            foreach (var date in Days(from, to).Where(d => !result.ContainsKey(d)))
            {
                result[date] = new DayTemperature(SeasonalClimate.AverageTemperature(date), TemperatureSource.Seasonal);
            }
            return result;
        }

        private async Task FetchAsync(string city, List<DateOnly> missing, DateOnly archiveEnd, DateOnly forecastEnd, DateOnly today,
            Dictionary<DateOnly, DayTemperature> result, CancellationToken cancellationToken)
        {
            try
            {
                var location = await _openMeteoClient.FindCityAsync(city, cancellationToken);
                if (location is null)
                {
                    _logger.LogWarning("City '{City}' was not found by Open-Meteo; using seasonal temperatures.", city);
                    return;
                }

                var past = missing.Where(d => d <= archiveEnd).ToList();
                if (past.Count > 0)
                {
                    var observed = await _openMeteoClient.GetHistoricalAsync(location, past.Min(), past.Max(), cancellationToken);
                    var newDays = observed.Where(d => past.Contains(d.Date)).ToList();
                    foreach (var day in newDays)
                    {
                        result[day.Date] = new DayTemperature((double)day.AvgTempC, TemperatureSource.Observed);
                    }
                    if (newDays.Count > 0)
                    {
                        await _weatherRepository.AddRangeAsync(newDays.Select(d => new WeatherData
                        {
                            City = city, RecordDate = d.Date, AvgTempC = d.AvgTempC, MinTempC = d.MinTempC, MaxTempC = d.MaxTempC
                        }), cancellationToken);
                    }
                }

                var recent = missing.Where(d => d > archiveEnd && d <= forecastEnd).ToList();
                if (recent.Count > 0)
                {
                    var forecast = await _openMeteoClient.GetForecastAsync(location, recent.Min(), recent.Max(), cancellationToken);
                    foreach (var day in forecast.Where(d => recent.Contains(d.Date)))
                    {
                        var source = day.Date < today ? TemperatureSource.Observed : TemperatureSource.Forecast;
                        result[day.Date] = new DayTemperature((double)day.AvgTempC, source);
                    }
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested
                && ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                // Timeout or network problem: the simulation falls back to seasonal temperatures.
                _logger.LogWarning(ex, "Open-Meteo request for '{City}' failed; using seasonal temperatures.", city);
            }
        }

        private static IEnumerable<DateOnly> Days(DateOnly from, DateOnly to)
        {
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                yield return d;
            }
        }
    }
}
