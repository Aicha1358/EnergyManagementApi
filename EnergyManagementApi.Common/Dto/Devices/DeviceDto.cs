namespace EnergyManagementApi.Common.Dto.Devices
{
    public class DeviceDto
    {
        public int DeviceId { get; set; }
        public int HouseId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int? TemplateId { get; set; }
        public string? TemplateName { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? EnergyClass { get; set; }
        public int RatedPowerW { get; set; }
        public decimal StandbyPowerW { get; set; }
        public decimal AvgDailyHours { get; set; }
        public bool IsShiftable { get; set; }
        public bool IsPortable { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        // Where the appliance is plugged in right now (null when unplugged).
        public int? CurrentOutletId { get; set; }
        public string? CurrentOutletName { get; set; }
        public string? CurrentRoomName { get; set; }
    }
}
