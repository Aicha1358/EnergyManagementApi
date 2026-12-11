using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Forecasting
{
    public interface IForecasterSelector
    {
        /// <summary>Linear regression with at least 14 days of data, otherwise the moving average.</summary>
        IConsumptionForecaster For(int historyDays);
    }

    public class ForecasterSelector : IForecasterSelector
    {
        public const int MinDaysForRegression = 14;

        private readonly IReadOnlyDictionary<ForecastMethod, IConsumptionForecaster> _forecasters;

        public ForecasterSelector(IEnumerable<IConsumptionForecaster> forecasters)
        {
            _forecasters = forecasters.ToDictionary(f => f.Method);
        }

        public IConsumptionForecaster For(int historyDays)
            => _forecasters[historyDays >= MinDaysForRegression ? ForecastMethod.LinearRegression : ForecastMethod.MovingAverage];
    }
}
