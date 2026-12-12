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

        public async Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(int simulationId, DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
        {
            var rows = await InRange(simulationId, from, to)
                .GroupBy(r => r.ReadingTime.Date)
                .Select(g => new { Day = g.Key, Kwh = g.Sum(r => r.TotalKwh), Standby = g.Sum(r => r.StandbyKwh), Cost = g.Sum(r => r.CostTl) })
                .OrderBy(x => x.Day)
                .ToListAsync(cancellationToken);
            return rows.Select(x => new DailyTotal(DateOnly.FromDateTime(x.Day), x.Kwh, x.Standby, x.Cost)).ToList();
        }

        public async Task<IReadOnlyList<MonthlyTotal>> GetMonthlyTotalsAsync(int simulationId, CancellationToken cancellationToken = default)
        {
            var days = await GetDailyTotalsAsync(simulationId, cancellationToken: cancellationToken);
            return days.GroupBy(d => new { d.Date.Year, d.Date.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new MonthlyTotal(g.Key.Year, g.Key.Month, g.Count(), g.Sum(d => d.TotalKwh), g.Sum(d => d.TotalCostTl)))
                .ToList();
        }

        public async Task<IReadOnlyList<ConsumerTotal>> GetConsumerTotalsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => await InRange(simulationId, from, to)
                .GroupBy(r => new { r.OutletId, r.DeviceId })
                .Select(g => new ConsumerTotal(g.Key.OutletId, g.Key.DeviceId, g.Sum(r => r.TotalKwh), g.Sum(r => r.StandbyKwh), g.Sum(r => r.CostTl)))
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<HourlyConsumerTotal>> GetHourlyConsumerTotalsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => await InRange(simulationId, from, to)
                .GroupBy(r => new { r.OutletId, r.DeviceId, r.ReadingTime.Hour })
                .Select(g => new HourlyConsumerTotal(g.Key.OutletId, g.Key.DeviceId, g.Key.Hour, g.Sum(r => r.TotalKwh), g.Sum(r => r.StandbyKwh)))
                .ToListAsync(cancellationToken);

        public async Task<ReadingGrandTotal> GetGrandTotalAsync(CancellationToken cancellationToken = default)
        {
            var count = await _table.AsNoTracking().LongCountAsync(cancellationToken);
            var kwh = count == 0 ? 0m : await _table.AsNoTracking().SumAsync(r => r.TotalKwh, cancellationToken);
            return new ReadingGrandTotal(count, kwh);
        }

        public async Task<IReadOnlyList<UnidentifiedLoadDay>> GetUnidentifiedLoadsAsync(int simulationId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var rows = await InRange(simulationId, from, to)
                .Where(r => r.DeviceId == null && r.ActiveKwh > 0)
                .GroupBy(r => new { r.OutletId, r.ReadingTime.Date })
                .Select(g => new { g.Key.OutletId, g.Key.Date, TotalKwh = g.Sum(r => r.TotalKwh), PowerW = g.Average(r => r.AvgPowerW) })
                .ToListAsync(cancellationToken);
            return rows
                .Select(r => new UnidentifiedLoadDay(r.OutletId, DateOnly.FromDateTime(r.Date), r.TotalKwh, Math.Round(r.PowerW, 0)))
                .OrderBy(r => r.Date).ThenBy(r => r.OutletId)
                .ToList();
        }

        private IQueryable<EnergyReading> InRange(int simulationId, DateOnly? from, DateOnly? to)
        {
            var query = _table.AsNoTracking().Where(r => r.SimulationId == simulationId);
            if (from.HasValue)
            {
                var start = from.Value.ToDateTime(TimeOnly.MinValue);
                query = query.Where(r => r.ReadingTime >= start);
            }
            if (to.HasValue)
            {
                var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(r => r.ReadingTime < endExclusive);
            }
            return query;
        }
    }
}
