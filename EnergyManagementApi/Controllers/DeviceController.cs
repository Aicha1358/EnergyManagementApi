using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Devices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DeviceController : ControllerBase
    {
        private readonly IDeviceService _deviceService;

        public DeviceController(IDeviceService deviceService)
        {
            _deviceService = deviceService;
        }

        [HttpGet("GetByHouse/{houseId:int}")]
        public async Task<ActionResult<IReadOnlyList<DeviceDto>>> GetByHouse(int houseId, CancellationToken cancellationToken)
            => Ok(await _deviceService.GetByHouseAsync(houseId, cancellationToken));

        [HttpGet("GetById/{id:int}")]
        public async Task<ActionResult<DeviceDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _deviceService.GetByIdAsync(id, cancellationToken));

        [HttpPost]
        [HasPermission(PermissionKeys.DevicesManage)]
        public async Task<ActionResult<DeviceDto>> InsertDevice(CreateDeviceRequest request, CancellationToken cancellationToken)
            => Ok(await _deviceService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}")]
        [HasPermission(PermissionKeys.DevicesManage)]
        public async Task<ActionResult<DeviceDto>> UpdateDevice(int id, UpdateDeviceRequest request, CancellationToken cancellationToken)
            => Ok(await _deviceService.UpdateAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(PermissionKeys.DevicesManage)]
        public async Task<IActionResult> DeleteDevice(int id, CancellationToken cancellationToken)
        {
            await _deviceService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }

        [HttpPost("{id:int}/Plug")]
        [HasPermission(PermissionKeys.DevicesManage)]
        public async Task<ActionResult<DeviceDto>> Plug(int id, PlugDeviceRequest request, CancellationToken cancellationToken)
            => Ok(await _deviceService.PlugAsync(id, request, cancellationToken));

        [HttpPost("{id:int}/Unplug")]
        [HasPermission(PermissionKeys.DevicesManage)]
        public async Task<ActionResult<DeviceDto>> Unplug(int id, CancellationToken cancellationToken)
            => Ok(await _deviceService.UnplugAsync(id, cancellationToken));
    }
}
