using EnergyManagementApi.Common.Dto.Alerts;
using EnergyManagementApi.Common.Dto.Consumption;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IAlertService
    {
        /// <summary>
        /// Runs every alert rule on a simulation's data up to AsOf (goal 80% / exceeded, abnormal day, unidentified load),
        /// stores the alerts not raised before and emails them to the owner if notifications are on. Returns the new alerts.
        /// </summary>
        Task<IReadOnlyList<AlertDto>> CheckHouseAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);

        /// <summary>Re-checks one goal against its month's latest data; silent when the house has no data yet.</summary>
        Task EvaluateGoalAsync(int goalId, CancellationToken cancellationToken = default);

        Task<AlertListDto> GetByHouseAsync(int houseId, bool unreadOnly, CancellationToken cancellationToken = default);
        Task MarkReadAsync(int alertId, CancellationToken cancellationToken = default);
        Task<int> MarkAllReadAsync(int houseId, CancellationToken cancellationToken = default);
        Task DeleteAsync(int alertId, CancellationToken cancellationToken = default);
    }
}
