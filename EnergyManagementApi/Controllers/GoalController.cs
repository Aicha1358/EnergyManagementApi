using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Goals;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.GoalsManage)]
    public class GoalController : ControllerBase
    {
        private readonly IGoalService _goalService;

        public GoalController(IGoalService goalService)
        {
            _goalService = goalService;
        }

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<GoalDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _goalService.GetByHouseAsync(houseId, cancellationToken));

        /// <summary>Creates or replaces the goal of a month.</summary>
        [HttpPut("{houseId:int}")]
        public async Task<ActionResult<GoalDto>> SaveGoal(int houseId, SaveGoalRequest request, CancellationToken cancellationToken)
            => Ok(await _goalService.SaveAsync(houseId, request, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteGoal(int id, CancellationToken cancellationToken)
        {
            await _goalService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
