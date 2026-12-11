using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Dashboard;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
    }
}
