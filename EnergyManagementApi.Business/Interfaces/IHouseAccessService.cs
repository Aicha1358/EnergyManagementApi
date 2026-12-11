using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Interfaces
{
    /// <summary>
    /// Single place for house ownership rules. Homeowners see and change only their own houses;
    /// users with houses.view_all (admin support) may view any house but never change it.
    /// A house the caller may not see is reported as not found, so ids of other users' houses are not revealed.
    /// </summary>
    public interface IHouseAccessService
    {
        Task<House> GetViewableHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<House> GetEditableHouseAsync(int houseId, CancellationToken cancellationToken = default);
    }
}
