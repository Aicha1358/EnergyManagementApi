using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Forecasts;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.ForecastView)]
    public class ForecastController : ControllerBase
    {
        private readonly IForecastService _forecastService;

        public ForecastController(IForecastService forecastService)
        {
            _forecastService = forecastService;
        }

        /// <summary>
        /// Forecast of the 7 days after AsOf, with accuracy. Saves the forecasts and the actual use of past ones.
        /// Optional query: simulationId, asOf (yyyy-MM-dd).
        /// </summary>
        [HttpGet("{houseId:int}")]
        public async Task<ActionResult<ForecastDto>> GetForecast(int houseId, [FromQuery] ConsumptionQuery query, CancellationToken cancellationToken)
            => Ok(await _forecastService.GetAsync(houseId, query, cancellationToken));
    }
}
