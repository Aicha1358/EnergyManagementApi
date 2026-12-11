using EnergyManagementApi.Common.Dto.Devices;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IDeviceService
    {
        Task<IReadOnlyList<DeviceDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<DeviceDto> GetByIdAsync(int deviceId, CancellationToken cancellationToken = default);
        Task<DeviceDto> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default);
        Task<DeviceDto> UpdateAsync(int deviceId, UpdateDeviceRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int deviceId, CancellationToken cancellationToken = default);
        Task<DeviceDto> PlugAsync(int deviceId, PlugDeviceRequest request, CancellationToken cancellationToken = default);
        Task<DeviceDto> UnplugAsync(int deviceId, CancellationToken cancellationToken = default);
    }
}
