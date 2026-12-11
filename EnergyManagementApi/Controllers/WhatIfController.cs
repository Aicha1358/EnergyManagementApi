using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.WhatIf;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.WhatIfUse)]
    public class WhatIfController : ControllerBase
    {
        private readonly IWhatIfService _whatIfService;

        public WhatIfController(IWhatIfService whatIfService)
        {
            _whatIfService = whatIfService;
        }

        /// <summary>Recalculates the month for the changes without saving. Optional query: simulationId, asOf.</summary>
        [HttpPost("Calculate/{houseId:int}")]
        public async Task<ActionResult<WhatIfResultDto>> Calculate(int houseId, [FromQuery] ConsumptionQuery query, CalculateWhatIfRequest request, CancellationToken cancellationToken)
            => Ok(await _whatIfService.CalculateAsync(houseId, query, request, cancellationToken));

        /// <summary>Calculates and saves a named scenario.</summary>
        [HttpPost("{houseId:int}")]
        public async Task<ActionResult<WhatIfResultDto>> SaveScenario(int houseId, [FromQuery] ConsumptionQuery query, SaveWhatIfRequest request, CancellationToken cancellationToken)
            => Ok(await _whatIfService.SaveAsync(houseId, query, request, cancellationToken));

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<WhatIfResultDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _whatIfService.GetByHouseAsync(houseId, cancellationToken));

        [HttpGet("GetById/{id:int}")]
        public async Task<ActionResult<WhatIfResultDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _whatIfService.GetByIdAsync(id, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteScenario(int id, CancellationToken cancellationToken)
        {
            await _whatIfService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
