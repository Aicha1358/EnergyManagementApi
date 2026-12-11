using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.WhatIf;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IWhatIfService
    {
        /// <summary>Recalculates the month for the given changes without saving anything (for switches and sliders).</summary>
        Task<WhatIfResultDto> CalculateAsync(int houseId, ConsumptionQuery query, CalculateWhatIfRequest request, CancellationToken cancellationToken = default);
        Task<WhatIfResultDto> SaveAsync(int houseId, ConsumptionQuery query, SaveWhatIfRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<WhatIfResultDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<WhatIfResultDto> GetByIdAsync(int scenarioId, CancellationToken cancellationToken = default);
        Task DeleteAsync(int scenarioId, CancellationToken cancellationToken = default);
    }
}
