namespace EnergyManagementApi.Business.Strategies.Simulation
{
    /// <summary>
    /// Relative weight of each hour (0-23) for each usage profile. Weights are normalised by the simulator,
    /// so only their proportions matter. Shiftable appliances use <see cref="NightShift"/> when moved to night hours.
    /// </summary>
    public static class HourlyUsagePatterns
    {
        private const double Low = 0.1;

        public static readonly double[] NightShift = Build(0, (22, 1), (23, 2), (0, 2), (1, 1.5), (2, 1), (3, 0.5));

        private static readonly Dictionary<UsageProfile, double[]> Patterns = new()
        {
            [UsageProfile.Continuous] = Enumerable.Repeat(1.0, 24).ToArray(),
            [UsageProfile.Refrigeration] = Enumerable.Repeat(1.0, 24).ToArray(),
            [UsageProfile.Cooking] = Build(Low, (7, 2), (8, 1.5), (12, 1.5), (13, 1), (18, 2), (19, 3), (20, 2)),
            // Laundry and dishwashing run in the evening peak by default: the time-shifting recommendation targets this.
            [UsageProfile.Laundry] = Build(Low, (10, 0.5), (11, 0.5), (18, 1), (19, 2), (20, 3), (21, 2)),
            [UsageProfile.Dishwashing] = Build(Low, (13, 0.5), (19, 1), (20, 3), (21, 3), (22, 1)),
            [UsageProfile.Heating] = Build(0.5, (6, 2), (7, 2), (8, 1), (17, 1), (18, 2), (19, 2.5), (20, 2.5), (21, 2), (22, 1.5), (23, 1)),
            [UsageProfile.Cooling] = Build(Low, (12, 1), (13, 1.5), (14, 2), (15, 2.5), (16, 2.5), (17, 2), (18, 1.5), (19, 1.2), (20, 1), (21, 0.8), (22, 0.6), (23, 0.4)),
            [UsageProfile.WaterHeating] = Build(Low, (6, 2), (7, 2.5), (8, 1), (19, 1.5), (20, 2), (21, 1.5)),
            [UsageProfile.Lighting] = Build(0.05, (6, 0.5), (7, 1), (8, 0.3), (17, 0.7), (18, 1.5), (19, 2.5), (20, 3), (21, 3), (22, 2), (23, 1)),
            [UsageProfile.Entertainment] = Build(Low, (12, 0.5), (13, 0.5), (18, 1), (19, 2), (20, 3), (21, 3), (22, 2), (23, 1)),
            [UsageProfile.Computing] = Build(Low, (9, 1), (10, 1), (11, 1), (12, 1), (13, 1), (14, 1), (15, 1), (16, 1), (17, 1), (19, 1.5), (20, 1.5), (21, 1.2), (22, 0.8)),
            [UsageProfile.PersonalCare] = Build(0, (7, 3), (8, 2), (21, 1), (22, 1)),
            [UsageProfile.Cleaning] = Build(0, (10, 2), (11, 2), (15, 1), (16, 1)),
            [UsageProfile.Generic] = Build(0.05, (8, 1), (9, 1), (10, 1), (11, 1), (12, 1), (13, 1), (14, 1), (15, 1), (16, 1), (17, 1), (18, 1), (19, 1), (20, 1), (21, 1), (22, 1))
        };

        public static double[] For(UsageProfile profile) => Patterns[profile];

        private static double[] Build(double baseline, params (int Hour, double Weight)[] peaks)
        {
            var weights = Enumerable.Repeat(baseline, 24).ToArray();
            foreach (var (hour, weight) in peaks)
            {
                weights[hour] = weight;
            }
            return weights;
        }
    }
}
