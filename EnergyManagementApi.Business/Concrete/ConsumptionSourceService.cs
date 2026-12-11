using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class ConsumptionSourceService : IConsumptionSourceService
    {
        private readonly IGenericRepository<Simulation> _simulationRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly TimeProvider _timeProvider;

        public ConsumptionSourceService(
            IGenericRepository<Simulation> simulationRepository,
            IHouseAccessService houseAccessService,
            TimeProvider timeProvider)
        {
            _simulationRepository = simulationRepository;
            _houseAccessService = houseAccessService;
            _timeProvider = timeProvider;
        }

        public async Task<ConsumptionSource> ResolveAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var house = await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);

            Simulation simulation;
            if (query.SimulationId.HasValue)
            {
                simulation = await _simulationRepository.GetFirstOrDefaultAsync(p => p.SimulationId == query.SimulationId && p.HouseId == houseId)
                             ?? throw new NotFoundException("Simulation not found.");
                if (simulation.Status != SimulationStatus.Completed)
                {
                    throw new BusinessRuleException("This simulation did not complete, so it has no data to show.");
                }
            }
            else
            {
                simulation = (await _simulationRepository.GetWhere(p => p.HouseId == houseId && p.Status == SimulationStatus.Completed))
                             .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.SimulationId)
                             .FirstOrDefault()
                             ?? throw new NotFoundException("This house has no consumption data yet. Run a simulation first.");
            }

            DateOnly asOf;
            if (query.AsOf.HasValue)
            {
                asOf = query.AsOf.Value;
                if (asOf < simulation.StartDate || asOf > simulation.EndDate)
                {
                    throw new BusinessRuleException($"The date must be within the simulation ({simulation.StartDate:yyyy-MM-dd} – {simulation.EndDate:yyyy-MM-dd}).");
                }
            }
            else
            {
                var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
                asOf = simulation.EndDate < today ? simulation.EndDate : today;
                if (asOf < simulation.StartDate)
                {
                    // A simulation entirely in the future: show its last day.
                    asOf = simulation.EndDate;
                }
            }

            return new ConsumptionSource(house, simulation, asOf);
        }
    }
}
