using System.Globalization;
using System.Text;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.Data;
using EnergyManagementApi.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.DataAccess.Concrete
{
    public class EnergyReadingRepository : GenericRepository<EnergyReading>, IEnergyReadingRepository
    {
        // Rows per INSERT statement; keeps each statement well under MySQL's max_allowed_packet.
        private const int RowsPerStatement = 2000;

        public EnergyReadingRepository(EnergyManagementContext context) : base(context)
        {
        }

        /// <summary>
        /// Inserts readings with multi-row INSERT statements in one transaction: about ten times faster than
        /// EF change tracking for a year of hourly data. Every value is a number or date produced by the
        /// simulator (never user text) and is written in invariant culture, so the SQL text is safe.
        /// </summary>
        public async Task BulkInsertAsync(IReadOnlyList<EnergyReading> readings, CancellationToken cancellationToken = default)
        {
            if (readings.Count == 0)
            {
                return;
            }

            var ownsTransaction = _context.Database.CurrentTransaction is null;
            var transaction = ownsTransaction ? await _context.Database.BeginTransactionAsync(cancellationToken) : null;
            try
            {
                for (var offset = 0; offset < readings.Count; offset += RowsPerStatement)
                {
                    var sql = BuildInsert(readings, offset, Math.Min(RowsPerStatement, readings.Count - offset));
                    await _context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
                }
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }

        private static string BuildInsert(IReadOnlyList<EnergyReading> readings, int offset, int count)
        {
            var sql = new StringBuilder(count * 110);
            sql.Append("INSERT INTO energy_readings (simulation_id, outlet_id, device_id, reading_time, active_kwh, standby_kwh, total_kwh, avg_power_w, cost_tl) VALUES ");
            for (var i = offset; i < offset + count; i++)
            {
                var r = readings[i];
                if (i > offset)
                {
                    sql.Append(',');
                }
                sql.Append(CultureInfo.InvariantCulture,
                    $"({r.SimulationId},{r.OutletId},{(r.DeviceId.HasValue ? r.DeviceId.Value.ToString(CultureInfo.InvariantCulture) : "NULL")},'{r.ReadingTime:yyyy-MM-dd HH:mm:ss}',{r.ActiveKwh},{r.StandbyKwh},{r.TotalKwh},{r.AvgPowerW},{r.CostTl})");
            }
            return sql.ToString();
        }

        public async Task<int> DeleteBySimulationAsync(int simulationId, CancellationToken cancellationToken = default)
            => await _table.Where(r => r.SimulationId == simulationId).ExecuteDeleteAsync(cancellationToken);

        public async Task<IReadOnlyList<SimulationTotals>> GetSimulationTotalsAsync(IReadOnlyCollection<int> simulationIds, CancellationToken cancellationToken = default)
            => await _table.AsNoTracking()
                .Where(r => simulationIds.Contains(r.SimulationId))
                .GroupBy(r => r.SimulationId)
                .Select(g => new SimulationTotals(g.Key, g.Count(), g.Sum(r => r.TotalKwh), g.Sum(r => r.CostTl)))
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(int simulationId, CancellationToken cancellationToken = default)
        {
            var rows = await _table.AsNoTracking()
                .Where(r => r.SimulationId == simulationId)
                .GroupBy(r => r.ReadingTime.Date)
                .Select(g => new { Day = g.Key, Kwh = g.Sum(r => r.TotalKwh), Cost = g.Sum(r => r.CostTl) })
                .OrderBy(x => x.Day)
                .ToListAsync(cancellationToken);
            return rows.Select(x => new DailyTotal(DateOnly.FromDateTime(x.Day), x.Kwh, x.Cost)).ToList();
        }
    }
}
