using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Detection;
using EnergyManagementApi.Common.Dto.Devices;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IDetectionService
    {
        /// <summary>Unknown loads of the last 30 days up to AsOf, with power-signature candidates.</summary>
        Task<DetectionDto> GetByHouseAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);

        /// <summary>Registers (or moves) the confirmed appliance onto the outlet, recorded as a power-signature detection.</summary>
        Task<DeviceDto> ConfirmAsync(int houseId, ConsumptionQuery query, ConfirmDetectionRequest request, CancellationToken cancellationToken = default);
    }
}
