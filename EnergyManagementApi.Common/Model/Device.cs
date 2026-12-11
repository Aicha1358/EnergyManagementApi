namespace EnergyManagementApi.Common.Model
{
    public class Device
    {
        public int DeviceId { get; set; }
        public int HouseId { get; set; }
        public int CategoryId { get; set; }
        public int? TemplateId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? EnergyClass { get; set; }

        // Copied from the template on purpose so they can be customised per appliance.
        public int RatedPowerW { get; set; }
        public decimal StandbyPowerW { get; set; }
        public decimal AvgDailyHours { get; set; }
        public bool IsShiftable { get; set; }
        public bool IsPortable { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
        public DeviceCategory? Category { get; set; }
        public DeviceTemplate? Template { get; set; }
        public ICollection<OutletConnection> OutletConnections { get; set; } = new List<OutletConnection>();
    }
}
