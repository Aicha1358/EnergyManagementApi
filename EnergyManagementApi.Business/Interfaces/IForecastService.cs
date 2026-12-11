using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Forecasts;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IForecastService
    {
        /// <summary>
        /// Forecasts the 7 days after AsOf and saves them; also saves the actual use of saved forecasts whose
        /// day has passed. Repeating the call with the same input gives the same result.
        /// </summary>
        Task<ForecastDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default);
    }
}
