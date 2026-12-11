using EnergyManagementApi.Common.Dto.Comparison;
using EnergyManagementApi.Common.Dto.Consumption;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IComparisonService
    {
        Task<ComparisonDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
    }
}
