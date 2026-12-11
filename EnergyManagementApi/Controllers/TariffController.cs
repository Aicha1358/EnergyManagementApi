using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Tariffs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TariffController : ControllerBase
    {
        private readonly ITariffService _tariffService;

        public TariffController(ITariffService tariffService)
        {
            _tariffService = tariffService;
        }

        [HttpGet("GetAll")]
        public async Task<ActionResult<IReadOnlyList<TariffDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _tariffService.GetAllAsync(cancellationToken));
    }
}
