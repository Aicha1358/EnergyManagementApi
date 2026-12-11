using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.HeatMap;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IHeatMapService
    {
        Task<HeatMapDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
        Task<RoomConsumptionDto> GetRoomAsync(int roomId, ConsumptionQuery query, CancellationToken cancellationToken = default);
    }
}
