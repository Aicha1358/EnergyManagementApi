using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Strategies.Forecasting
{
    /// <summary>A forecasting method (Strategy pattern): learns from past days, predicts a day's kWh.</summary>
    public interface IConsumptionForecaster
    {
        ForecastMethod Method { get; }

        /// <summary>Fits the method to past days (oldest first) and returns a predictor of kWh from temperature.</summary>
        IForecastModel Fit(IReadOnlyList<ForecastSample> history);
    }

    public interface IForecastModel
    {
        double Predict(double temperatureC);

        /// <summary>Regression coefficients (kWh = Intercept + Slope × °C); null for methods without them.</summary>
        double? Slope { get; }
        double? Intercept { get; }
    }
}
