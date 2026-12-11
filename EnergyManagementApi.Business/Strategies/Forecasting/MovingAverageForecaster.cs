using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Forecasting
{
    /// <summary>Average of the last 7 days (fewer when there are fewer); ignores temperature.</summary>
    public class MovingAverageForecaster : IConsumptionForecaster
    {
        public const int WindowDays = 7;

        public ForecastMethod Method => ForecastMethod.MovingAverage;

        public IForecastModel Fit(IReadOnlyList<ForecastSample> history)
        {
            if (history.Count == 0)
            {
                throw new ArgumentException("At least one past day is needed.", nameof(history));
            }
            var average = history.Skip(Math.Max(0, history.Count - WindowDays)).Average(s => s.Kwh);
            return new Model(average);
        }

        private sealed record Model(double Average) : IForecastModel
        {
            public double Predict(double temperatureC) => Average;
            public double? Slope => null;
            public double? Intercept => null;
        }
    }
}
