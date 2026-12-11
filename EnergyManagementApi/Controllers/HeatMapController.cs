using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.HeatMap;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.HeatMapView)]
    public class HeatMapController : ControllerBase
    {
        private readonly IHeatMapService _heatMapService;

        public HeatMapController(IHeatMapService heatMapService)
        {
            _heatMapService = heatMapService;
        }

        /// <summary>Floor plan rooms with their monthly use. Optional query: simulationId, asOf (yyyy-MM-dd).</summary>
        [HttpGet("{houseId:int}")]
        public async Task<ActionResult<HeatMapDto>> GetHeatMap(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _heatMapService.GetAsync(houseId, query, cancellationToken));

        /// <summary>Side panel of one room: appliances, change from last month, recommendations.</summary>
        [HttpGet("Room/{roomId:int}")]
        public async Task<ActionResult<RoomConsumptionDto>> GetRoom(int roomId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _heatMapService.GetRoomAsync(roomId, query, cancellationToken));
    }
}
