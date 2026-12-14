using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Forecasting;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Forecasts;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class ForecastService : IForecastService
    {
        public const int HorizonDays = 7;
        public const int TrainingWindowDays = 60;
        public const int AccuracyWindowDays = 30;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Forecast> _forecastRepository;
        private readonly ITemperatureProvider _temperatureProvider;
        private readonly IForecasterSelector _forecasterSelector;
        private readonly TimeProvider _timeProvider;

        public ForecastService(
            IConsumptionSourceService sourceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Forecast> forecastRepository,
            ITemperatureProvider temperatureProvider,
            IForecasterSelector forecasterSelector,
            TimeProvider timeProvider)
        {
            _sourceService = sourceService;
            _readingRepository = readingRepository;
            _forecastRepository = forecastRepository;
            _temperatureProvider = temperatureProvider;
            _forecasterSelector = forecasterSelector;
            _timeProvider = timeProvider;
        }

        public async Task<ForecastDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var simulation = source.Simulation;
            var asOf = source.AsOf;

            // History: up to 90 days before AsOf: the last 60 train the model, the last 30 are also used to test it.
            var windowStart = asOf.AddDays(-(TrainingWindowDays + AccuracyWindowDays - 1));
            var historyStart = windowStart > simulation.StartDate ? windowStart : simulation.StartDate;
            var daily = await _readingRepository.GetDailyTotalsAsync(simulation.SimulationId, historyStart, asOf, cancellationToken);
            var temperatures = await _temperatureProvider.GetDailyTemperaturesAsync(
                source.House.City, historyStart, asOf.AddDays(HorizonDays), cancellationToken);

            var samples = new List<ForecastSample>();
            for (var d = historyStart; d <= asOf; d = d.AddDays(1))
            {
                var kwh = daily.FirstOrDefault(x => x.Date == d)?.TotalKwh ?? 0;
                samples.Add(new ForecastSample(d, temperatures[d].AvgTempC, (double)kwh));
            }

            var training = samples.Skip(Math.Max(0, samples.Count - TrainingWindowDays)).ToList();
            var forecaster = _forecasterSelector.For(training.Count);
            var model = forecaster.Fit(training);

            // Cost per kWh of recent use turns kWh into TL (it reflects when in the day the house uses energy).
            var recent = daily.Where(d => d.Date > asOf.AddDays(-AccuracyWindowDays)).ToList();
            var recentKwh = recent.Sum(d => d.TotalKwh);
            var pricePerKwh = recentKwh > 0 ? recent.Sum(d => d.TotalCostTl) / recentKwh : 0;

            var days = Enumerable.Range(1, HorizonDays).Select(offset =>
            {
                var date = asOf.AddDays(offset);
                var temperature = temperatures[date];
                var kwh = (decimal)model.Predict(temperature.AvgTempC);
                return new ForecastDayDto
                {
                    Date = date,
                    TemperatureC = Math.Round((decimal)temperature.AvgTempC, 1),
                    TemperatureSource = temperature.Source.ToString(),
                    PredictedKwh = ConsumptionMath.Kwh(kwh),
                    PredictedCostTl = ConsumptionMath.Tl(kwh * pricePerKwh)
                };
            }).ToList();

            await SaveForecastsAsync(houseId, days, forecaster, cancellationToken);
            var tracked = await TrackPastForecastsAsync(houseId, source, daily, cancellationToken);
            foreach (var day in tracked)
            {
                if (temperatures.TryGetValue(day.Date, out var temperature))
                {
                    day.TemperatureC = Math.Round((decimal)temperature.AvgTempC, 1);
                }
            }
            var backtest = Backtest(samples, asOf);
            var tested = samples.Where(s => s.Kwh > 0 && backtest.ContainsKey(s.Date)).ToList();
            var mape = Mape(tested.Select(s => (backtest[s.Date], s.Kwh)));
            var mapeDays = tested.Count;

            return new ForecastDto
            {
                HouseId = houseId,
                SimulationId = simulation.SimulationId,
                AsOf = asOf,
                Method = forecaster.Method,
                TrainingDays = training.Count,
                Slope = model.Slope.HasValue ? Math.Round((decimal)model.Slope.Value, 4) : null,
                Intercept = model.Intercept.HasValue ? Math.Round((decimal)model.Intercept.Value, 4) : null,
                MapePercent = mape,
                MapeDays = mapeDays,
                Days = days,
                Tracked = tracked,
                History = samples.Where(s => s.Date > asOf.AddDays(-AccuracyWindowDays))
                    .Select(s => new ForecastHistoryDayDto
                    {
                        Date = s.Date,
                        ActualKwh = ConsumptionMath.Kwh((decimal)s.Kwh),
                        PredictedKwh = backtest.TryGetValue(s.Date, out var predicted) ? ConsumptionMath.Kwh((decimal)predicted) : null,
                        TemperatureC = Math.Round((decimal)s.TemperatureC, 1)
                    }).ToList(),
                TrackedMapePercent = Mape(tracked.Where(t => t.ActualKwh > 0).Select(t => ((double)t.PredictedKwh, (double)t.ActualKwh)))
            };
        }

        /// <summary>Saves the 7 forecasts; a newer forecast replaces an older one for the same day (loaded rows are tracked).</summary>
        private async Task SaveForecastsAsync(int houseId, IReadOnlyList<ForecastDayDto> days, IConsumptionForecaster forecaster, CancellationToken cancellationToken)
        {
            var dates = days.Select(d => d.Date).ToList();
            var existing = (await _forecastRepository.GetWhere(p => p.HouseId == houseId && dates.Contains(p.ForecastDate)))
                .ToDictionary(f => f.ForecastDate);
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var added = new List<Forecast>();

            foreach (var day in days)
            {
                if (existing.TryGetValue(day.Date, out var forecast))
                {
                    forecast.PredictedKwh = day.PredictedKwh;
                    forecast.PredictedCostTl = day.PredictedCostTl;
                    forecast.Method = forecaster.Method;
                    forecast.ActualKwh = null;
                    forecast.CreatedAt = now;
                }
                else
                {
                    added.Add(new Forecast
                    {
                        HouseId = houseId,
                        ForecastDate = day.Date,
                        PredictedKwh = day.PredictedKwh,
                        PredictedCostTl = day.PredictedCostTl,
                        Method = forecaster.Method,
                        CreatedAt = now
                    });
                }
            }

            if (added.Count > 0)
            {
                await _forecastRepository.AddRangeAsync(added, cancellationToken);
            }
            else
            {
                await _forecastRepository.SaveChangesAsync(cancellationToken);
            }
        }

        /// <summary>Fills in the actual use of saved forecasts whose day has passed (on or before AsOf).</summary>
        private async Task<IReadOnlyList<TrackedForecastDto>> TrackPastForecastsAsync(
            int houseId, ConsumptionSource source, IReadOnlyList<DailyTotal> daily, CancellationToken cancellationToken)
        {
            var from = source.AsOf.AddDays(-(AccuracyWindowDays - 1));
            var asOf = source.AsOf;
            var simulationStart = source.Simulation.StartDate;
            var past = (await _forecastRepository.GetWhere(p => p.HouseId == houseId && p.ForecastDate >= from && p.ForecastDate <= asOf))
                .OrderBy(f => f.ForecastDate)
                .ToList();

            var changed = false;
            foreach (var forecast in past.Where(f => f.ActualKwh is null && f.ForecastDate >= simulationStart))
            {
                forecast.ActualKwh = ConsumptionMath.Kwh(daily.FirstOrDefault(d => d.Date == forecast.ForecastDate)?.TotalKwh ?? 0);
                changed = true;
            }
            if (changed)
            {
                await _forecastRepository.SaveChangesAsync(cancellationToken);
            }

            return past.Where(f => f.ActualKwh.HasValue).Select(f => new TrackedForecastDto
            {
                Date = f.ForecastDate,
                PredictedKwh = f.PredictedKwh,
                ActualKwh = f.ActualKwh!.Value,
                ErrorPercent = f.ActualKwh > 0 ? Math.Round(Math.Abs(f.PredictedKwh - f.ActualKwh.Value) * 100 / f.ActualKwh.Value, 1) : null
            }).ToList();
        }

        /// <summary>
        /// Predicts each of the last 30 days from the days before it only (with the method that much data
        /// would choose) and measures the error. Days need at least 7 earlier days to be tested.
        /// </summary>
        private Dictionary<DateOnly, double> Backtest(IReadOnlyList<ForecastSample> samples, DateOnly asOf)
        {
            var predictions = new Dictionary<DateOnly, double>();
            for (var i = 0; i < samples.Count; i++)
            {
                var day = samples[i];
                if (day.Date <= asOf.AddDays(-AccuracyWindowDays) || i < MovingAverageForecaster.WindowDays)
                {
                    continue;
                }
                var training = samples.Skip(Math.Max(0, i - TrainingWindowDays)).Take(Math.Min(i, TrainingWindowDays)).ToList();
                var model = _forecasterSelector.For(training.Count).Fit(training);
                predictions[day.Date] = Math.Max(0, model.Predict(day.TemperatureC));
            }
            return predictions;
        }

        private static decimal? Mape(IEnumerable<(double Predicted, double Actual)> pairs)
        {
            var list = pairs.Where(p => p.Actual > 0).ToList();
            return list.Count == 0 ? null : Math.Round((decimal)(list.Average(p => Math.Abs(p.Predicted - p.Actual) / p.Actual) * 100), 1);
        }
    }
}
