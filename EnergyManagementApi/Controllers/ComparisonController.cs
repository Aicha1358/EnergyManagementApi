using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Comparison;
using EnergyManagementApi.Common.Dto.Consumption;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.ComparisonView)]
    public class ComparisonController : ControllerBase
    {
        private readonly IComparisonService _comparisonService;

        public ComparisonController(IComparisonService comparisonService)
        {
            _comparisonService = comparisonService;
        }

        /// <summary>This month against last month. Optional query: simulationId, asOf (yyyy-MM-dd).</summary>
        [HttpGet("{houseId:int}")]
        public async Task<ActionResult<ComparisonDto>> GetComparison(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _comparisonService.GetAsync(houseId, query, cancellationToken));
    }
}
