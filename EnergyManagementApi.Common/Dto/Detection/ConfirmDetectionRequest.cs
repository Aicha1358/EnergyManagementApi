namespace EnergyManagementApi.Common.Dto.Detection
{
    /// <summary>
    /// Confirms what was on an outlet: either a new appliance from a catalogue model (TemplateId, optional
    /// DeviceName / EnergyClass) or one of the house's existing appliances (DeviceId). It is plugged into the outlet.
    /// </summary>
    public class ConfirmDetectionRequest
    {
        public int OutletId { get; set; }
        public int? TemplateId { get; set; }
        public int? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public string? EnergyClass { get; set; }
    }
}
