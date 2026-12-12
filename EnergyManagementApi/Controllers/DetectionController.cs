using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Detection;
using EnergyManagementApi.Common.Dto.Devices;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    /// <summary>Detecting appliances on outlets by their power signature.</summary>
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.DevicesManage)]
    public class DetectionController : ControllerBase
    {
        private readonly IDetectionService _detectionService;

        public DetectionController(IDetectionService detectionService)
        {
            _detectionService = detectionService;
        }

        /// <summary>Unknown loads of the last 30 days and the appliances they may be. Optional query: simulationId, asOf.</summary>
        [HttpGet("{houseId:int}")]
        public async Task<ActionResult<DetectionDto>> GetByHouse(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _detectionService.GetByHouseAsync(houseId, query, cancellationToken));

        [HttpPost("Confirm/{houseId:int}")]
        public async Task<ActionResult<DeviceDto>> Confirm(int houseId, [FromQuery] ConsumptionQuery query, ConfirmDetectionRequest request, CancellationToken cancellationToken)
            => Ok(await _detectionService.ConfirmAsync(houseId, query, request, cancellationToken));
    }
}
