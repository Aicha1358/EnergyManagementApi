using EnergyManagementApi.Common.Dto.Houses;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IHouseService
    {
        Task<IReadOnlyList<HouseDto>> GetMyHousesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HouseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<HouseDto> GetByIdAsync(int houseId, CancellationToken cancellationToken = default);
        Task<HouseDto> CreateAsync(SaveHouseRequest request, CancellationToken cancellationToken = default);
        Task<HouseDto> UpdateAsync(int houseId, SaveHouseRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int houseId, CancellationToken cancellationToken = default);
    }
}
