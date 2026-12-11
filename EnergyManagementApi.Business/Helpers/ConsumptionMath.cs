namespace EnergyManagementApi.Business.Helpers
{
    public static class ConsumptionMath
    {
        public static decimal Kwh(decimal value) => Math.Round(value, 3);
        public static decimal Tl(decimal value) => Math.Round(value, 2);

        public static decimal Percent(decimal part, decimal whole) => whole <= 0 ? 0 : Math.Round(part * 100 / whole, 1);

        /// <summary>
        /// Change of the average daily value between two periods, so a partly covered month compares fairly.
        /// Null when there is nothing to compare against.
        /// </summary>
        public static decimal? DailyAverageChange(decimal current, int currentDays, decimal? previous, int previousDays)
        {
            if (previous is null || previousDays <= 0 || currentDays <= 0 || previous.Value <= 0)
            {
                return null;
            }
            var currentAverage = current / currentDays;
            var previousAverage = previous.Value / previousDays;
            return Math.Round((currentAverage - previousAverage) * 100 / previousAverage, 1);
        }
    }
}
