using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.DataAccess.Interfaces
{
    public record SimulationTotals(int SimulationId, int ReadingCount, decimal TotalKwh, decimal TotalCostTl);

    public record DailyTotal(DateOnly Date, decimal TotalKwh, decimal StandbyKwh, decimal TotalCostTl);

    public record MonthlyTotal(int Year, int Month, int DaysCovered, decimal TotalKwh, decimal TotalCostTl);

    /// <summary>Use of one appliance on one outlet; DeviceId is null for unidentified loads.</summary>
    public record ConsumerTotal(int OutletId, int? DeviceId, decimal TotalKwh, decimal StandbyKwh, decimal CostTl);

    /// <summary>Use of one appliance on one outlet in one hour of the day (0-23), summed over the days.</summary>
    public record HourlyConsumerTotal(int OutletId, int? DeviceId, int Hour, decimal TotalKwh, decimal StandbyKwh);

    /// <summary>Use of an outlet by no registered appliance on one day, and the average power drawn while it ran.</summary>
    public record ReadingGrandTotal(long ReadingCount, decimal TotalKwh);

    public record UnidentifiedLoadDay(int OutletId, DateOnly Date, decimal TotalKwh, decimal RunningPowerW);

    /// <summary>
    /// energy_readings is the largest table (one row per outlet, appliance and hour), so it gets
    /// set-based queries and a bulk insert instead of the generic per-entity methods.
    /// </summary>
    public interface IEnergyReadingRepository : IGenericRepository<EnergyReading>
    {
        Task BulkInsertAsync(IReadOnlyList<EnergyReading> readings, CancellationToken cancellationToken = default);
        Task<int> DeleteBySimulationAsync(int simulationId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SimulationTotals>> GetSimulationTotalsAsync(IReadOnlyCollection<int> simulationIds, CancellationToken cancellationToken = default);
        /// <summary>Daily totals, optionally limited to the dates from..to (inclusive).</summary>
        Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(int simulationId, DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<MonthlyTotal>> GetMonthlyTotalsAsync(int simulationId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ConsumerTotal>> GetConsumerTotalsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HourlyConsumerTotal>> GetHourlyConsumerTotalsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        /// <summary>All readings of all simulations (for the system overview and the public home page).</summary>
        Task<ReadingGrandTotal> GetGrandTotalAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<UnidentifiedLoadDay>> GetUnidentifiedLoadsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
