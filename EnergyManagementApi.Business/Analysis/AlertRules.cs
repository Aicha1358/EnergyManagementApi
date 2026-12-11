using System.Globalization;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Analysis
{
    /// <summary>An alert a rule wants to raise. The message is deterministic, so the same finding is never stored twice.</summary>
    public record AlertCandidate(AlertType Type, int? OutletId, string Message);

    /// <summary>The alert rules of the goals and alerts feature, as pure functions of the measured data.</summary>
    public static class AlertRules
    {
        public const decimal WarningShare = 0.8m;
        public const int AbnormalBaselineDays = 14;
        public const int AbnormalMinBaselineDays = 7;
        public const decimal AbnormalFactor = 1.5m;
        public const decimal AbnormalMinExtraKwh = 2m;

        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        /// <summary>80% and exceeded alerts of a monthly goal, dated on the day the threshold was crossed.</summary>
        public static IEnumerable<AlertCandidate> Goal(ConsumptionGoal goal, IReadOnlyList<DailyTotal> monthDays)
        {
            var month = goal.GoalMonth.ToString("MMMM yyyy", En);
            foreach (var (target, unit, value) in new (decimal? Target, string Unit, Func<DailyTotal, decimal> Value)[]
                     {
                         (goal.TargetKwh, "kWh", d => d.TotalKwh),
                         (goal.TargetCostTl, "TL", d => d.TotalCostTl)
                     })
            {
                if (target is not > 0)
                {
                    continue;
                }
                var targetText = $"{target.Value.ToString("0.##", En)} {unit}";
                var warnDay = CrossingDay(monthDays, value, target.Value * WarningShare);
                var exceedDay = CrossingDay(monthDays, value, target.Value);
                if (goal.AlertAt80 && warnDay.HasValue)
                {
                    yield return new AlertCandidate(AlertType.GoalReached80, null,
                        $"On {warnDay:yyyy-MM-dd} you used 80% of your {month} goal of {targetText}.");
                }
                if (goal.AlertOnExceed && exceedDay.HasValue)
                {
                    yield return new AlertCandidate(AlertType.GoalExceeded, null,
                        $"On {exceedDay:yyyy-MM-dd} you exceeded your {month} goal of {targetText}.");
                }
            }
        }

        /// <summary>Days using at least 1.5 times (and 2 kWh more than) the average of the 14 days before them.</summary>
        public static IEnumerable<AlertCandidate> Abnormal(IReadOnlyList<DailyTotal> days, DateOnly from)
        {
            var byDate = days.ToDictionary(d => d.Date);
            foreach (var day in days.Where(d => d.Date >= from).OrderBy(d => d.Date))
            {
                var baseline = Enumerable.Range(1, AbnormalBaselineDays)
                    .Select(i => day.Date.AddDays(-i))
                    .Where(byDate.ContainsKey)
                    .Select(d => byDate[d].TotalKwh)
                    .ToList();
                if (baseline.Count < AbnormalMinBaselineDays)
                {
                    continue;
                }
                var usual = baseline.Average();
                if (day.TotalKwh >= usual * AbnormalFactor && day.TotalKwh - usual >= AbnormalMinExtraKwh)
                {
                    yield return new AlertCandidate(AlertType.AbnormalConsumption, null,
                        $"Unusually high use on {day.Date:yyyy-MM-dd}: {day.TotalKwh.ToString("0.0", En)} kWh, " +
                        $"{(day.TotalKwh / usual).ToString("0.0", En)} times your usual {usual.ToString("0.0", En)} kWh a day.");
                }
            }
        }

        /// <summary>
        /// Loads on outlets with no registered appliance whose power matches no catalogue model. Loads that match
        /// one can be identified by their power signature and raise no alert.
        /// </summary>
        public static IEnumerable<AlertCandidate> Unidentified(
            IEnumerable<UnidentifiedLoadDay> loads, IReadOnlyCollection<DeviceTemplate> templates,
            IReadOnlyDictionary<int, string> outletNames, Func<DateOnly, bool> enabledOn)
        {
            foreach (var load in loads.Where(l => enabledOn(l.Date)))
            {
                if (PowerSignatureMatcher.Match(load.RunningPowerW, templates).Count > 0)
                {
                    continue;
                }
                var outlet = outletNames.TryGetValue(load.OutletId, out var name) ? name : $"outlet {load.OutletId}";
                yield return new AlertCandidate(AlertType.UnidentifiedLoad, load.OutletId,
                    $"Unidentified load on {outlet} on {load.Date:yyyy-MM-dd}: about {load.RunningPowerW.ToString("0", En)} W, " +
                    $"{load.TotalKwh.ToString("0.00", En)} kWh. No catalogue appliance draws this power.");
            }
        }

        private static DateOnly? CrossingDay(IEnumerable<DailyTotal> days, Func<DailyTotal, decimal> value, decimal threshold)
        {
            var sum = 0m;
            foreach (var day in days.OrderBy(d => d.Date))
            {
                sum += value(day);
                if (sum >= threshold)
                {
                    return day.Date;
                }
            }
            return null;
        }
    }
}
