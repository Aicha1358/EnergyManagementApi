using EnergyManagementApi.Common.Dto.Outlets;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Mapping
{
    public static class OutletMappings
    {
        public static OutletDto ToDto(this Outlet outlet, string roomName, IEnumerable<OutletConnection> openConnections) => new()
        {
            OutletId = outlet.OutletId,
            RoomId = outlet.RoomId,
            RoomName = roomName,
            OutletName = outlet.OutletName,
            OutletType = outlet.OutletType,
            IsActive = outlet.IsActive,
            ConnectedDevices = openConnections.Select(c => new ConnectedDeviceDto
            {
                ConnectionId = c.ConnectionId,
                DeviceId = c.DeviceId,
                DeviceName = c.Device?.DeviceName ?? string.Empty,
                PluggedAt = c.PluggedAt,
                Detection = c.Detection,
                IsConfirmed = c.IsConfirmed
            }).ToList()
        };

        public static void ApplyFrom(this Outlet outlet, UpdateOutletRequest request)
        {
            outlet.OutletName = request.OutletName.Trim();
            outlet.OutletType = request.OutletType;
            outlet.IsActive = request.IsActive;
        }
    }
}
