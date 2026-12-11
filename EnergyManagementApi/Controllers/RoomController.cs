using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RoomController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<RoomDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _roomService.GetByHouseAsync(houseId, cancellationToken));

        [HttpPost]
        [HasPermission(PermissionKeys.FloorPlanManage)]
        public async Task<ActionResult<RoomDto>> InsertRoom(CreateRoomRequest request, CancellationToken cancellationToken)
            => Ok(await _roomService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}")]
        [HasPermission(PermissionKeys.FloorPlanManage)]
        public async Task<ActionResult<RoomDto>> UpdateRoom(int id, UpdateRoomRequest request, CancellationToken cancellationToken)
            => Ok(await _roomService.UpdateAsync(id, request, cancellationToken));

        [HttpPut("UpdateLayout")]
        [HasPermission(PermissionKeys.FloorPlanManage)]
        public async Task<ActionResult<IReadOnlyList<RoomDto>>> UpdateLayout(UpdateRoomLayoutRequest request, CancellationToken cancellationToken)
            => Ok(await _roomService.UpdateLayoutAsync(request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(PermissionKeys.FloorPlanManage)]
        public async Task<IActionResult> DeleteRoom(int id, CancellationToken cancellationToken)
        {
            await _roomService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
