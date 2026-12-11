using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Outlets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OutletController : ControllerBase
    {
        private readonly IOutletService _outletService;

        public OutletController(IOutletService outletService)
        {
            _outletService = outletService;
        }

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<OutletDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _outletService.GetByHouseAsync(houseId, cancellationToken));

        [HttpGet("GetByRoom/{roomId:int}")]
        public async Task<ActionResult<IReadOnlyList<OutletDto>>> GetByRoom(int roomId, CancellationToken cancellationToken)
            => Ok(await _outletService.GetByRoomAsync(roomId, cancellationToken));

        [HttpPost]
        [HasPermission(PermissionKeys.OutletsManage)]
        public async Task<ActionResult<OutletDto>> InsertOutlet(CreateOutletRequest request, CancellationToken cancellationToken)
            => Ok(await _outletService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}")]
        [HasPermission(PermissionKeys.OutletsManage)]
        public async Task<ActionResult<OutletDto>> UpdateOutlet(int id, UpdateOutletRequest request, CancellationToken cancellationToken)
            => Ok(await _outletService.UpdateAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(PermissionKeys.OutletsManage)]
        public async Task<IActionResult> DeleteOutlet(int id, CancellationToken cancellationToken)
        {
            await _outletService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
