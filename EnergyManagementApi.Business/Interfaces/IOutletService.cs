using EnergyManagementApi.Common.Dto.Outlets;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IOutletService
    {
        Task<IReadOnlyList<OutletDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<OutletDto>> GetByRoomAsync(int roomId, CancellationToken cancellationToken = default);
        Task<OutletDto> CreateAsync(CreateOutletRequest request, CancellationToken cancellationToken = default);
        Task<OutletDto> UpdateAsync(int outletId, UpdateOutletRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int outletId, CancellationToken cancellationToken = default);
    }
}
