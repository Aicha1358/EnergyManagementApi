using EnergyManagementApi.Common.Dto.Tariffs;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface ITariffService
    {
        Task<IReadOnlyList<TariffDto>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
