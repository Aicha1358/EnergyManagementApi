using EnergyManagementApi.Common.Dto.Simulations;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface ISimulationService
    {
        Task<SimulationDto> RunAsync(RunSimulationRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SimulationDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default);
        Task<SimulationDto> GetByIdAsync(int simulationId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DailyConsumptionDto>> GetDailyAsync(int simulationId, CancellationToken cancellationToken = default);
        Task DeleteAsync(int simulationId, CancellationToken cancellationToken = default);
    }
}
