namespace EnergyManagementApi.Business.Helpers
{
    /// <summary>
    /// Fallback climate when no weather data can be fetched: a smooth yearly curve typical of a
    /// temperate Turkish city (about 4 °C in late January, about 25 °C in late July).
    /// </summary>
    public static class SeasonalClimate
    {
        private const double YearlyMean = 14.5;
        private const double Amplitude = 10.5;
        private const int ColdestDayOfYear = 20;

        public static double AverageTemperature(DateOnly date)
            => YearlyMean - Amplitude * Math.Cos(2 * Math.PI * (date.DayOfYear - ColdestDayOfYear) / 365.25);
    }
}
