namespace EnergyManagementApi.Common.Constants
{
    public static class SimulationLimits
    {
        /// <summary>
        /// Most simulations one house may keep. Each one stores an hourly reading per appliance
        /// (about 8,760 rows per appliance for a year), so old runs must be deleted before new ones.
        /// </summary>
        public const int MaxPerHouse = 10;

        /// <summary>
        /// A simulation may start at most this many days before today and end at most this many days after it.
        /// The window matches the 30 days the forecast chart shows, and the weather forecast reaches about 16 days ahead.
        /// </summary>
        public const int DaysAroundToday = 15;
    }
}
