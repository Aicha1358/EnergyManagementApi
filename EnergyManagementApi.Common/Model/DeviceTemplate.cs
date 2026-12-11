namespace EnergyManagementApi.Common.Model
{
    public class DeviceTemplate
    {
        public int TemplateId { get; set; }
        public int CategoryId { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public int RatedPowerW { get; set; }
        public int MinPowerW { get; set; }
        public int MaxPowerW { get; set; }
        public decimal StandbyPowerW { get; set; }
        public decimal AvgDailyHours { get; set; }
        public bool IsShiftable { get; set; }
        public bool IsPortable { get; set; }

        public DeviceCategory? Category { get; set; }
    }
}
