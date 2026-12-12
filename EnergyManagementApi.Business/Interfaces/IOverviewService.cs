using EnergyManagementApi.Common.Dto.Overview;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IOverviewService
    {
        Task<SystemOverviewDto> GetSystemOverviewAsync(CancellationToken cancellationToken = default);
        Task<HomeStatsDto> GetHomeStatsAsync(CancellationToken cancellationToken = default);
    }
}
