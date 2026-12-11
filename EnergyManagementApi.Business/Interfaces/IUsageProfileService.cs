using EnergyManagementApi.Business.Analysis;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IUsageProfileService
    {
        /// <summary>Hourly use of every appliance over the given number of days up to AsOf (cut at the simulation start).</summary>
        Task<HouseUsageProfile> BuildAsync(ConsumptionSource source, int days, CancellationToken cancellationToken = default);
    }
}
