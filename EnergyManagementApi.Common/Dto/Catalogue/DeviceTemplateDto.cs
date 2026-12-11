namespace EnergyManagementApi.Common.Dto.Catalogue
{
    public class DeviceTemplateDto
    {
        public int TemplateId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public int RatedPowerW { get; set; }
        public int MinPowerW { get; set; }
        public int MaxPowerW { get; set; }
        public decimal StandbyPowerW { get; set; }
        public decimal AvgDailyHours { get; set; }
        public bool IsShiftable { get; set; }
        public bool IsPortable { get; set; }
    }
}
