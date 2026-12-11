using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.DataAccess.Interfaces
{
    public record SimulationTotals(int SimulationId, int ReadingCount, decimal TotalKwh, decimal TotalCostTl);

    public record DailyTotal(DateOnly Date, decimal TotalKwh, decimal TotalCostTl);

    /// <summary>
    /// energy_readings is the largest table (one row per outlet, appliance and hour), so it gets
    /// set-based queries and a bulk insert instead of the generic per-entity methods.
    /// </summary>
    public interface IEnergyReadingRepository : IGenericRepository<EnergyReading>
    {
        Task BulkInsertAsync(IReadOnlyList<EnergyReading> readings, CancellationToken cancellationToken = default);
        Task<int> DeleteBySimulationAsync(int simulationId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SimulationTotals>> GetSimulationTotalsAsync(IReadOnlyCollection<int> simulationIds, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(int simulationId, CancellationToken cancellationToken = default);
    }
}
