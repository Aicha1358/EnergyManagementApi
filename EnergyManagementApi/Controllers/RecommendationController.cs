using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Recommendations;
using EnergyManagementApi.Common.Enum;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.RecommendationsManage)]
    public class RecommendationController : ControllerBase
    {
        private readonly IRecommendationService _recommendationService;

        public RecommendationController(IRecommendationService recommendationService)
        {
            _recommendationService = recommendationService;
        }

        /// <summary>Analyses the 30 days up to AsOf and stores the recommendations. Optional query: simulationId, asOf.</summary>
        [HttpPost("Generate/{houseId:int}")]
        public async Task<ActionResult<RecommendationListDto>> Generate(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _recommendationService.GenerateAsync(houseId, query, cancellationToken));

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<RecommendationListDto>> GetByHouse(int houseId, [FromQuery] RecommendationStatus? status, CancellationToken cancellationToken)
            => Ok(await _recommendationService.GetByHouseAsync(houseId, status, cancellationToken));

        /// <summary>Marks a recommendation Applied or Rejected (or back to Pending).</summary>
        [HttpPut("{id:int}/Status")]
        public async Task<ActionResult<RecommendationDto>> UpdateStatus(int id, UpdateRecommendationStatusRequest request, CancellationToken cancellationToken)
            => Ok(await _recommendationService.SetStatusAsync(id, request, cancellationToken));
    }
}
