namespace EnergyManagementApi.Business.Analysis
{
    /// <summary>What one shiftable appliance would save by running in a tariff's cheapest hours.</summary>
    public record ShiftSaving(ApplianceUsage Usage, decimal PeakKwh, decimal SavingTl);

    /// <summary>
    /// Moving shiftable appliances (washing machine, dishwasher...) out of a tariff's most expensive hours into
    /// its cheapest ones. Shared by the time-shifting and tariff-change rules so both use the same figures.
    /// Values are for the analysis window; multiply by MonthFactor for a month.
    /// </summary>
    public class LoadShifting
    {
        public decimal[] Prices { get; }
        public IReadOnlyList<int> PeakHours { get; }
        public IReadOnlyList<int> CheapHours { get; }
        public IReadOnlyList<ShiftSaving> Savings { get; }
        public decimal TotalSavingTl => Savings.Sum(s => s.SavingTl);

        public LoadShifting(HouseUsageProfile context, decimal[] prices)
        {
            Prices = prices;
            var peakPrice = prices.Max();
            var cheapPrice = prices.Min();
            PeakHours = Enumerable.Range(0, 24).Where(h => prices[h] == peakPrice).ToList();
            CheapHours = Enumerable.Range(0, 24).Where(h => prices[h] == cheapPrice).ToList();

            Savings = peakPrice <= cheapPrice
                ? Array.Empty<ShiftSaving>()
                : context.Appliances
                    .Where(a => a.Device.IsShiftable && a.Device.IsActive)
                    .Select(a =>
                    {
                        var peakKwh = PeakHours.Sum(h => a.TotalKwhByHour[h] - a.StandbyKwhByHour[h]);
                        return new ShiftSaving(a, peakKwh, peakKwh * (peakPrice - cheapPrice));
                    })
                    .Where(s => s.SavingTl > 0)
                    .ToList();
        }

        /// <summary>Hours as a clock range, e.g. 17,...,21 -> "17:00-22:00" and 22,23,0,...,5 -> "22:00-06:00".</summary>
        public static string HourRange(IReadOnlyList<int> hours)
        {
            var set = hours.ToHashSet();
            var start = hours.FirstOrDefault(h => !set.Contains((h + 23) % 24));
            var end = start;
            while (set.Contains(end % 24) && end - start < 24)
            {
                end++;
            }
            return $"{start:00}:00-{end % 24:00}:00";
        }
    }
}
