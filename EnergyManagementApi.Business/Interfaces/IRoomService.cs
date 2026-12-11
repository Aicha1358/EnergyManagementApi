using EnergyManagementApi.Common.Dto.Rooms;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IRoomService
    {
        Task<IReadOnlyList<RoomDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<RoomDto> CreateAsync(CreateRoomRequest request, CancellationToken cancellationToken = default);
        Task<RoomDto> UpdateAsync(int roomId, UpdateRoomRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RoomDto>> UpdateLayoutAsync(UpdateRoomLayoutRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int roomId, CancellationToken cancellationToken = default);
    }
}
