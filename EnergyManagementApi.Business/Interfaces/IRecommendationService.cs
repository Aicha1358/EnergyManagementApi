using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Recommendations;
using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IRecommendationService
    {
        /// <summary>
        /// Runs every rule on the 30 days up to AsOf and stores the results. Pending recommendations are
        /// refreshed or removed when no longer valid; ones the user applied or rejected are not suggested again.
        /// </summary>
        Task<RecommendationListDto> GenerateAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
        Task<RecommendationListDto> GetByHouseAsync(int houseId, RecommendationStatus? status, CancellationToken cancellationToken = default);
        Task<RecommendationDto> SetStatusAsync(int recommendationId, UpdateRecommendationStatusRequest request, CancellationToken cancellationToken = default);
    }
}
