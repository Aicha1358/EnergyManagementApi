using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Interfaces
{
    /// <summary>
    /// The simulation and the day a consumption view is about. "This month" runs from the first day of
    /// AsOf's month (or the simulation's first day, if later) to AsOf.
    /// </summary>
    public record ConsumptionSource(House House, Simulation Simulation, DateOnly AsOf)
    {
        public DateOnly MonthStart => Max(new DateOnly(AsOf.Year, AsOf.Month, 1), Simulation.StartDate);
        public int DaysInMonth => DateTime.DaysInMonth(AsOf.Year, AsOf.Month);
        public int MonthDaysCovered => AsOf.DayNumber - MonthStart.DayNumber + 1;

        /// <summary>The previous calendar month as far as the simulation covers it; null when it covers none of it.</summary>
        public (DateOnly From, DateOnly To)? PreviousMonth
        {
            get
            {
                var first = new DateOnly(AsOf.Year, AsOf.Month, 1).AddMonths(-1);
                var last = first.AddMonths(1).AddDays(-1);
                var from = Max(first, Simulation.StartDate);
                var to = last < Simulation.EndDate ? last : Simulation.EndDate;
                return from <= to ? (from, to) : null;
            }
        }

        private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;
    }

    public interface IConsumptionSourceService
    {
        /// <summary>
        /// Checks the user may view the house, then picks the requested simulation (or the latest completed
        /// one) and the AsOf day (requested, else the simulation's last day or today, whichever is earlier).
        /// </summary>
        Task<ConsumptionSource> ResolveAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
    }
}
