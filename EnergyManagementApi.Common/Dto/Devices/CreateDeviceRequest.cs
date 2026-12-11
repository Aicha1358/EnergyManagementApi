namespace EnergyManagementApi.Common.Dto.Devices
{
    /// <summary>
    /// Adds an appliance. With a template, power values are copied from it unless overridden here;
    /// without a template, CategoryId and RatedPowerW are required.
    /// </summary>
    public class CreateDeviceRequest
    {
        public int HouseId { get; set; }
        public int? TemplateId { get; set; }
        public int? CategoryId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? EnergyClass { get; set; }

        // Optional overrides of the template defaults.
        public int? RatedPowerW { get; set; }
        public decimal? StandbyPowerW { get; set; }
        public decimal? AvgDailyHours { get; set; }
        public bool? IsShiftable { get; set; }
        public bool? IsPortable { get; set; }

        /// <summary>When set, the appliance is plugged into this outlet right away.</summary>
        public int? OutletId { get; set; }
    }
}
