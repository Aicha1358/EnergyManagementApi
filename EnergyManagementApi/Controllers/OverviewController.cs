using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Overview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OverviewController : ControllerBase
    {
        private readonly IOverviewService _overviewService;

        public OverviewController(IOverviewService overviewService)
        {
            _overviewService = overviewService;
        }

        /// <summary>System overview for administrators.</summary>
        [HttpGet("System")]
        [HasPermission(PermissionKeys.SystemOverview)]
        public async Task<ActionResult<SystemOverviewDto>> GetSystemOverview(CancellationToken cancellationToken)
            => Ok(await _overviewService.GetSystemOverviewAsync(cancellationToken));

        /// <summary>Anonymous figures shown on the public home page.</summary>
        [HttpGet("Home")]
        [AllowAnonymous]
        [ResponseCache(Duration = 60)]
        public async Task<ActionResult<HomeStatsDto>> GetHomeStats(CancellationToken cancellationToken)
            => Ok(await _overviewService.GetHomeStatsAsync(cancellationToken));
    }
}
