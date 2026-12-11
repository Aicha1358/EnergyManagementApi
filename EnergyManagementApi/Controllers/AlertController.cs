using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Alerts;
using EnergyManagementApi.Common.Dto.Consumption;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.GoalsManage)]
    public class AlertController : ControllerBase
    {
        private readonly IAlertService _alertService;

        public AlertController(IAlertService alertService)
        {
            _alertService = alertService;
        }

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<AlertListDto>> GetByHouse(int houseId, [FromQuery] bool unreadOnly, CancellationToken cancellationToken)
            => Ok(await _alertService.GetByHouseAsync(houseId, unreadOnly, cancellationToken));

        /// <summary>Runs the alert rules now (they also run after every simulation). Optional query: simulationId, asOf.</summary>
        [HttpPost("Check/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<AlertDto>>> Check(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _alertService.CheckHouseAsync(houseId, query, cancellationToken));

        [HttpPut("{id:int}/Read")]
        public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
        {
            await _alertService.MarkReadAsync(id, cancellationToken);
            return NoContent();
        }

        [HttpPut("ReadAll/{houseId:int}")]
        public async Task<ActionResult<int>> MarkAllRead(int houseId, CancellationToken cancellationToken)
            => Ok(await _alertService.MarkAllReadAsync(houseId, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAlert(int id, CancellationToken cancellationToken)
        {
            await _alertService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
