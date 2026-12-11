using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Forecasting
{
    /// <summary>Least-squares line of daily kWh against daily mean temperature.</summary>
    public class LinearRegressionForecaster : IConsumptionForecaster
    {
        public ForecastMethod Method => ForecastMethod.LinearRegression;

        public IForecastModel Fit(IReadOnlyList<ForecastSample> history)
        {
            if (history.Count < 2)
            {
                throw new ArgumentException("At least two past days are needed.", nameof(history));
            }

            var meanT = history.Average(s => s.TemperatureC);
            var meanK = history.Average(s => s.Kwh);
            var sxx = history.Sum(s => (s.TemperatureC - meanT) * (s.TemperatureC - meanT));
            var sxy = history.Sum(s => (s.TemperatureC - meanT) * (s.Kwh - meanK));

            // Temperature that barely changed explains nothing: the line is flat at the mean.
            var slope = sxx < 1e-6 ? 0 : sxy / sxx;
            return new Model(slope, meanK - slope * meanT);
        }

        private sealed record Model(double SlopeValue, double InterceptValue) : IForecastModel
        {
            // A line can go below zero far outside the learned temperatures; use is never negative.
            public double Predict(double temperatureC) => Math.Max(0, InterceptValue + SlopeValue * temperatureC);
            public double? Slope => SlopeValue;
            public double? Intercept => InterceptValue;
        }
    }
}
