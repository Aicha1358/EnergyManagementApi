namespace EnergyManagementApi.Common.Constants
{
    public static class SimulationLimits
    {
        /// <summary>
        /// Most simulations one house may keep. Each one stores an hourly reading per appliance
        /// (about 8,760 rows per appliance for a year), so old runs must be deleted before new ones.
        /// </summary>
        public const int MaxPerHouse = 10;
    }
}
