using EnergyManagementApi.Common.Dto.Devices;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Mapping
{
    public static class DeviceMappings
    {
        public static DeviceDto ToDto(this Device device, Outlet? currentOutlet = null, string? currentRoomName = null) => new()
        {
            DeviceId = device.DeviceId,
            HouseId = device.HouseId,
            CategoryId = device.CategoryId,
            CategoryName = device.Category?.CategoryName ?? string.Empty,
            TemplateId = device.TemplateId,
            TemplateName = device.Template?.TemplateName,
            DeviceName = device.DeviceName,
            Brand = device.Brand,
            EnergyClass = device.EnergyClass,
            RatedPowerW = device.RatedPowerW,
            StandbyPowerW = device.StandbyPowerW,
            AvgDailyHours = device.AvgDailyHours,
            IsShiftable = device.IsShiftable,
            IsPortable = device.IsPortable,
            IsActive = device.IsActive,
            CreatedAt = device.CreatedAt,
            CurrentOutletId = currentOutlet?.OutletId,
            CurrentOutletName = currentOutlet?.OutletName,
            CurrentRoomName = currentRoomName
        };

        public static void ApplyFrom(this Device device, UpdateDeviceRequest request)
        {
            device.DeviceName = request.DeviceName.Trim();
            device.Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
            device.EnergyClass = string.IsNullOrWhiteSpace(request.EnergyClass) ? null : request.EnergyClass.Trim().ToUpperInvariant();
            device.RatedPowerW = request.RatedPowerW;
            device.StandbyPowerW = request.StandbyPowerW;
            device.AvgDailyHours = request.AvgDailyHours;
            device.IsShiftable = request.IsShiftable;
            device.IsPortable = request.IsPortable;
            device.IsActive = request.IsActive;
        }
    }
}
