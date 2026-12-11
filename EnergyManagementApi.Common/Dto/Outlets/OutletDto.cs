using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Outlets
{
    public class OutletDto
    {
        public int OutletId { get; set; }
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string OutletName { get; set; } = string.Empty;
        public OutletType OutletType { get; set; }
        public bool IsActive { get; set; }
        public IReadOnlyList<ConnectedDeviceDto> ConnectedDevices { get; set; } = Array.Empty<ConnectedDeviceDto>();
    }
}
