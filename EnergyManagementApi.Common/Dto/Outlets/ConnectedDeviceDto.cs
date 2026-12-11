using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Outlets
{
    public class ConnectedDeviceDto
    {
        public int ConnectionId { get; set; }
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public DateTime PluggedAt { get; set; }
        public DetectionMethod Detection { get; set; }
        public bool IsConfirmed { get; set; }
    }
}
