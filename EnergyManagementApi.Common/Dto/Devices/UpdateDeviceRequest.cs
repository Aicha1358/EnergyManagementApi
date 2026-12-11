namespace EnergyManagementApi.Common.Dto.Devices
{
    public class UpdateDeviceRequest
    {
        public string DeviceName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? EnergyClass { get; set; }
        public int RatedPowerW { get; set; }
        public decimal StandbyPowerW { get; set; }
        public decimal AvgDailyHours { get; set; }
        public bool IsShiftable { get; set; }
        public bool IsPortable { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
