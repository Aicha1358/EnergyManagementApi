using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Simulations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    /// <summary>
    /// Running and deleting needs simulations.run on an owned house. Reading results is allowed to the
    /// house owner and to support roles with houses.view_all; the service checks which one applies.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SimulationController : ControllerBase
    {
        private readonly ISimulationService _simulationService;

        public SimulationController(ISimulationService simulationService)
        {
            _simulationService = simulationService;
        }

        [HttpPost("Run")]
        [HasPermission(PermissionKeys.SimulationsRun)]
        public async Task<ActionResult<SimulationDto>> Run(RunSimulationRequest request, CancellationToken cancellationToken)
            => Ok(await _simulationService.RunAsync(request, cancellationToken));

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<SimulationDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _simulationService.GetByHouseAsync(houseId, cancellationToken));

        [HttpGet("GetById/{id:int}")]
        public async Task<ActionResult<SimulationDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _simulationService.GetByIdAsync(id, cancellationToken));

        [HttpGet("{id:int}/Daily")]
        public async Task<ActionResult<IReadOnlyList<DailyConsumptionDto>>> GetDaily(int id, CancellationToken cancellationToken)
            => Ok(await _simulationService.GetDailyAsync(id, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(PermissionKeys.SimulationsRun)]
        public async Task<IActionResult> DeleteSimulation(int id, CancellationToken cancellationToken)
        {
            await _simulationService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
