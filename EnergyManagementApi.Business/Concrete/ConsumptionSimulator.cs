using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Simulation;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Concrete
{
    public class ConsumptionSimulator : IConsumptionSimulator
    {
        private const int Hours = 24;

        // Appliances used in separate runs (a wash cycle, a vacuuming) rather than spread over the day.
        private static readonly HashSet<UsageProfile> RunBasedProfiles = new()
        {
            UsageProfile.Laundry, UsageProfile.Dishwashing, UsageProfile.Cooking,
            UsageProfile.PersonalCare, UsageProfile.Cleaning
        };

        // Typical power of appliances that are not registered (W); used for unidentified loads.
        // Most fall inside a catalogue power range (power-signature detection can suggest a match); 3500 W matches none.
        private static readonly int[] UnknownLoadPowers = { 900, 1200, 1500, 1800, 2000, 2200, 3500 };
        private const double UnknownLoadDailyChance = 0.2;

        public IReadOnlyList<EnergyReading> Simulate(SimulationInput input)
        {
            var random = new Random(input.SimulationId);
            var readings = new List<EnergyReading>();
            var devices = input.Devices.OrderBy(d => d.Device.DeviceId).ToList();
            var profiles = devices.ToDictionary(d => d.Device.DeviceId, d => DeviceUsageClassifier.Classify(d.Device));

            for (var date = input.StartDate; date <= input.EndDate; date = date.AddDays(1))
            {
                var temperature = input.Scenario.AdjustTemperature(input.Temperatures[date].AvgTempC);

                foreach (var placed in devices)
                {
                    var profile = profiles[placed.Device.DeviceId];
                    var active = BuildActiveHours(placed.Device, profile, date, temperature, input, random);
                    var powerW = placed.Device.RatedPowerW * (0.92 + random.NextDouble() * 0.13);
                    var standbyW = input.Scenario.KeepsStandby(profile) ? (double)placed.Device.StandbyPowerW : 0.0;
                    AddDayReadings(readings, input, placed.OutletId, placed.Device.DeviceId, date, active, powerW, standbyW);
                }

                if (input.IncludeUnidentifiedLoads)
                {
                    AddUnidentifiedLoads(readings, input, date, random);
                }
            }
            return readings;
        }

        /// <summary>Fraction (0-1) of each hour the appliance is running on the given day.</summary>
        private static double[] BuildActiveHours(Device device, UsageProfile profile, DateOnly date, double temperature, SimulationInput input, Random random)
        {
            var scenario = input.Scenario;
            var dailyHours = (double)device.AvgDailyHours
                * scenario.UsageFactor(profile)
                * ClimateFactor(profile, temperature, date, input.HouseHeating)
                * DayFactor(profile, date, random);
            dailyHours = Math.Min(dailyHours, Hours);

            var weights = device.IsShiftable && scenario.ShiftsToNight
                ? HourlyUsagePatterns.NightShift
                : HourlyUsagePatterns.For(profile);

            return RunBasedProfiles.Contains(profile)
                ? PlaceRuns(dailyHours, weights, random)
                : Spread(dailyHours, weights);
        }

        /// <summary>How weather and daylight change use: heaters on cold days, air conditioners on hot days...</summary>
        private static double ClimateFactor(UsageProfile profile, double temperature, DateOnly date, HeatingType houseHeating) => profile switch
        {
            // Main heating runs long on cold days; a portable heater in a gas-heated home is only used now and then.
            UsageProfile.Heating when houseHeating == HeatingType.ElectricHeater => Math.Clamp((18 - temperature) / 6, 0, 3),
            UsageProfile.Heating => 0.5 * Math.Clamp((12 - temperature) / 12, 0, 1),
            // An air conditioner (or heat pump) that is also the main heating works in winter as well.
            UsageProfile.Cooling when houseHeating is HeatingType.AirConditioner or HeatingType.HeatPump
                => Math.Clamp((temperature - 22) / 5, 0, 3) + Math.Clamp((16 - temperature) / 8, 0, 2),
            UsageProfile.Cooling => Math.Clamp((temperature - 22) / 5, 0, 3),
            UsageProfile.Refrigeration => Math.Clamp(1 + 0.02 * (temperature - 20), 0.7, 1.4),
            UsageProfile.WaterHeating => Math.Clamp(1 + 0.025 * (15 - temperature), 0.6, 1.5),
            // Longer evenings in winter: peak around the winter solstice (day 355).
            UsageProfile.Lighting => 1 + 0.3 * Math.Cos(2 * Math.PI * (date.DayOfYear - 355) / 365.25),
            _ => 1.0
        };

        /// <summary>Day-to-day variation and weekend habits.</summary>
        private static double DayFactor(UsageProfile profile, DateOnly date, Random random)
        {
            if (profile is UsageProfile.Continuous or UsageProfile.Refrigeration)
            {
                return 0.95 + random.NextDouble() * 0.1;
            }

            var weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var weekendFactor = !weekend ? 1.0 : profile switch
            {
                UsageProfile.Cooking or UsageProfile.Entertainment or UsageProfile.Laundry or UsageProfile.Cleaning => 1.25,
                UsageProfile.Computing => 0.85,
                _ => 1.05
            };
            return weekendFactor * (0.75 + random.NextDouble() * 0.5);
        }

        /// <summary>Spreads the day's hours in proportion to the weights; a full hour's overflow goes to the others.</summary>
        private static double[] Spread(double dailyHours, double[] weights)
        {
            var active = new double[Hours];
            var remaining = dailyHours;
            for (var pass = 0; pass < 5 && remaining > 1e-9; pass++)
            {
                var open = Enumerable.Range(0, Hours).Where(h => active[h] < 1 && weights[h] > 0).ToList();
                var total = open.Sum(h => weights[h]);
                if (total <= 0)
                {
                    break;
                }

                var placed = 0.0;
                foreach (var h in open)
                {
                    var add = Math.Min(1 - active[h], remaining * weights[h] / total);
                    active[h] += add;
                    placed += add;
                }
                remaining -= placed;
            }
            return active;
        }

        /// <summary>Places runs of up to one hour at hours drawn from the weights (busier hours are likelier).</summary>
        private static double[] PlaceRuns(double dailyHours, double[] weights, Random random)
        {
            var active = new double[Hours];
            var remaining = dailyHours;
            while (remaining > 1e-9)
            {
                var hour = PickHour(weights, active, random);
                if (hour < 0)
                {
                    break;
                }
                var add = Math.Min(Math.Min(1.0, remaining), 1 - active[hour]);
                active[hour] += add;
                remaining -= add;
            }
            return active;
        }

        private static int PickHour(double[] weights, double[] active, Random random)
        {
            var total = 0.0;
            for (var h = 0; h < Hours; h++)
            {
                total += active[h] < 1 ? weights[h] : 0;
            }
            if (total <= 0)
            {
                return -1;
            }

            var target = random.NextDouble() * total;
            for (var h = 0; h < Hours; h++)
            {
                if (active[h] >= 1)
                {
                    continue;
                }
                target -= weights[h];
                if (target <= 0)
                {
                    return h;
                }
            }
            return Array.FindLastIndex(active, a => a < 1);
        }

        /// <summary>Occasional unknown appliances (a borrowed heater, a guest's hair dryer) on empty free outlets.</summary>
        private static void AddUnidentifiedLoads(List<EnergyReading> readings, SimulationInput input, DateOnly date, Random random)
        {
            foreach (var outletId in input.EmptyFreeOutletIds.OrderBy(id => id))
            {
                if (random.NextDouble() >= UnknownLoadDailyChance)
                {
                    continue;
                }
                var powerW = UnknownLoadPowers[random.Next(UnknownLoadPowers.Length)] * (0.95 + random.NextDouble() * 0.1);
                var hours = 0.2 + random.NextDouble() * 0.8;
                var active = PlaceRuns(hours, HourlyUsagePatterns.For(UsageProfile.Generic), random);
                AddDayReadings(readings, input, outletId, null, date, active, powerW, 0);
            }
        }

        private static void AddDayReadings(List<EnergyReading> readings, SimulationInput input, int outletId, int? deviceId,
            DateOnly date, double[] active, double powerW, double standbyW)
        {
            for (var hour = 0; hour < Hours; hour++)
            {
                var activeKwh = Round(active[hour] * powerW / 1000);
                var standbyKwh = Round((1 - active[hour]) * standbyW / 1000);
                var totalKwh = activeKwh + standbyKwh;
                if (totalKwh <= 0)
                {
                    continue;
                }

                readings.Add(new EnergyReading
                {
                    SimulationId = input.SimulationId,
                    OutletId = outletId,
                    DeviceId = deviceId,
                    ReadingTime = date.ToDateTime(new TimeOnly(hour, 0)),
                    ActiveKwh = activeKwh,
                    StandbyKwh = standbyKwh,
                    TotalKwh = totalKwh,
                    // What a smart plug reports: the power drawn while running (standby power when it only idled).
                    AvgPowerW = Math.Round((decimal)(active[hour] > 0 ? powerW : standbyW), 2),
                    CostTl = Math.Round(totalKwh * input.HourlyPrices[hour], 4)
                });
            }
        }

        private static decimal Round(double kwh) => Math.Round((decimal)kwh, 4);
    }
}
