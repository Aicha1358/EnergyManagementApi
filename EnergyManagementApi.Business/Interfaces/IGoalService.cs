using EnergyManagementApi.Common.Dto.Goals;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IGoalService
    {
        Task<IReadOnlyList<GoalDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);

        /// <summary>Creates or replaces the goal of a month, then checks it against that month's latest data.</summary>
        Task<GoalDto> SaveAsync(int houseId, SaveGoalRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int goalId, CancellationToken cancellationToken = default);
    }
}
