using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Analysis
{
    /// <summary>A What If action with the entities it refers to already loaded and checked.</summary>
    public record ResolvedWhatIfAction(
        WhatIfActionType Type, ApplianceUsage? Appliance, byte? NewStartHour, decimal? HoursReduced,
        DeviceTemplate? NewTemplate, TariffPrices? NewTariff);

    public record WhatIfStep(ResolvedWhatIfAction Action, decimal SavingKwh, decimal SavingTl);

    public record WhatIfOutcome(
        decimal BaselineKwh, decimal BaselineCostTl, decimal ResultKwh, decimal ResultCostTl,
        decimal[] BaselineKwhByHour, decimal[] ResultKwhByHour, IReadOnlyList<WhatIfStep> Steps);

    /// <summary>
    /// Recalculates a month of use and cost after a list of changes, hour by hour, from the house's measured
    /// profile. Pure computation: the same profile and actions always give the same result. Monthly figures.
    /// </summary>
    public static class WhatIfCalculator
    {
        private const int Hours = 24;
        private const byte DefaultNightStartHour = 22;

        public static WhatIfOutcome Calculate(HouseUsageProfile profile, IReadOnlyList<ResolvedWhatIfAction> actions)
        {
            var state = new State(profile);
            var baselineKwh = state.TotalKwh();
            var baselineCost = state.Cost();
            var baselineByHour = state.KwhByHour();
            var steps = new List<WhatIfStep>();

            foreach (var action in actions)
            {
                var kwhBefore = state.TotalKwh();
                var costBefore = state.Cost();
                Apply(state, action, profile.WindowDays);
                steps.Add(new WhatIfStep(action,
                    (kwhBefore - state.TotalKwh()) * profile.MonthFactor,
                    (costBefore - state.Cost()) * profile.MonthFactor));
            }

            return new WhatIfOutcome(
                baselineKwh * profile.MonthFactor, baselineCost * profile.MonthFactor,
                state.TotalKwh() * profile.MonthFactor, state.Cost() * profile.MonthFactor,
                baselineByHour.Select(k => k / profile.WindowDays).ToArray(),
                state.KwhByHour().Select(k => k / profile.WindowDays).ToArray(),
                steps);
        }

        /// <summary>The first hour of the cheapest period of a multi-rate tariff, else 22:00.</summary>
        public static byte NightStartHour(decimal[] prices)
        {
            var cheapest = prices.Min();
            if (cheapest == prices.Max())
            {
                return DefaultNightStartHour;
            }
            var cheapHours = Enumerable.Range(0, Hours).Where(h => prices[h] == cheapest).ToHashSet();
            return (byte)cheapHours.First(h => !cheapHours.Contains((h + Hours - 1) % Hours));
        }

        private static void Apply(State state, ResolvedWhatIfAction action, int days)
        {
            switch (action.Type)
            {
                case WhatIfActionType.ShiftToNight:
                    Shift(state.Of(action.Appliance!), action.NewStartHour ?? NightStartHour(state.Prices), days);
                    break;
                case WhatIfActionType.ReduceUsage:
                    Reduce(state.Of(action.Appliance!), action.HoursReduced!.Value, days);
                    break;
                case WhatIfActionType.ReplaceDevice:
                    Replace(state.Of(action.Appliance!), action.NewTemplate);
                    break;
                case WhatIfActionType.ChangeTariff:
                    state.Prices = action.NewTariff!.HourlyPrices;
                    break;
            }
        }

        /// <summary>Runs the appliance's daily active use as one block starting at the given hour.</summary>
        private static void Shift(Load load, byte startHour, int days)
        {
            var activeKwh = load.Active.Sum();
            if (activeKwh <= 0)
            {
                return;
            }
            var block = (int)Math.Clamp(Math.Ceiling(load.DailyActiveHours(days)), 1, 8);
            Array.Clear(load.Active);
            for (var i = 0; i < block; i++)
            {
                load.Active[(startHour + i) % Hours] = activeKwh / block;
            }
        }

        /// <summary>Fewer hours a day: active use drops in every hour; the freed time is spent on standby.</summary>
        private static void Reduce(Load load, decimal hoursReduced, int days)
        {
            var dailyHours = load.DailyActiveHours(days);
            if (dailyHours <= 0)
            {
                return;
            }
            var keep = Math.Max(0, dailyHours - hoursReduced) / dailyHours;
            var powerKw = load.Device.RatedPowerW / 1000m;
            var standbyKw = load.Device.StandbyPowerW / 1000m;
            for (var h = 0; h < Hours; h++)
            {
                var removed = load.Active[h] * (1 - keep);
                load.Active[h] -= removed;
                if (powerKw > 0)
                {
                    load.Standby[h] += removed / powerKw * standbyKw;
                }
            }
        }

        /// <summary>A new A+++ model; with a template, its rated and standby power replace the old ones.</summary>
        private static void Replace(Load load, DeviceTemplate? template)
        {
            var device = load.Device;
            var powerRatio = template is not null && device.RatedPowerW > 0 ? (decimal)template.RatedPowerW / device.RatedPowerW : 1m;
            var activeFactor = powerRatio * (1 - EnergyClassEfficiency.SavingShareToBest(device.EnergyClass));
            var standbyFactor = template is not null && device.StandbyPowerW > 0 ? template.StandbyPowerW / device.StandbyPowerW : 1m;
            for (var h = 0; h < Hours; h++)
            {
                load.Active[h] *= activeFactor;
                load.Standby[h] *= standbyFactor;
            }
        }

        private sealed class Load
        {
            public Device Device { get; init; } = null!;
            public decimal[] Active { get; } = new decimal[Hours];
            public decimal[] Standby { get; } = new decimal[Hours];

            public decimal DailyActiveHours(int days)
                => Device.RatedPowerW <= 0 || days <= 0 ? 0 : Active.Sum() / days / (Device.RatedPowerW / 1000m);
        }

        private sealed class State
        {
            private readonly Dictionary<int, Load> _loads = new();
            private readonly decimal[] _other = new decimal[Hours];

            public decimal[] Prices { get; set; }

            public State(HouseUsageProfile profile)
            {
                Prices = profile.CurrentTariff.HourlyPrices;
                for (var h = 0; h < Hours; h++)
                {
                    _other[h] = profile.HouseKwhByHour[h];
                }
                foreach (var appliance in profile.Appliances)
                {
                    var load = new Load { Device = appliance.Device };
                    for (var h = 0; h < Hours; h++)
                    {
                        load.Standby[h] = appliance.StandbyKwhByHour[h];
                        load.Active[h] = appliance.TotalKwhByHour[h] - appliance.StandbyKwhByHour[h];
                        // What is left in _other is the use of unidentified loads.
                        _other[h] -= appliance.TotalKwhByHour[h];
                    }
                    _loads[appliance.Device.DeviceId] = load;
                }
            }

            public Load Of(ApplianceUsage appliance) => _loads[appliance.Device.DeviceId];

            public decimal[] KwhByHour()
            {
                var total = (decimal[])_other.Clone();
                foreach (var load in _loads.Values)
                {
                    for (var h = 0; h < Hours; h++)
                    {
                        total[h] += load.Active[h] + load.Standby[h];
                    }
                }
                return total;
            }

            public decimal TotalKwh() => KwhByHour().Sum();

            public decimal Cost()
            {
                var byHour = KwhByHour();
                var cost = 0m;
                for (var h = 0; h < Hours; h++)
                {
                    cost += byHour[h] * Prices[h];
                }
                return cost;
            }
        }
    }
}
