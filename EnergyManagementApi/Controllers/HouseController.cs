using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Houses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class HouseController : ControllerBase
    {
        private readonly IHouseService _houseService;

        public HouseController(IHouseService houseService)
        {
            _houseService = houseService;
        }

        [HttpGet("GetMyHouses")]
        [HasPermission(PermissionKeys.HousesManage)]
        public async Task<ActionResult<IReadOnlyList<HouseDto>>> GetMyHouses(CancellationToken cancellationToken)
            => Ok(await _houseService.GetMyHousesAsync(cancellationToken));

        [HttpGet("GetAll")]
        [HasPermission(PermissionKeys.HousesViewAll)]
        public async Task<ActionResult<IReadOnlyList<HouseDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _houseService.GetAllAsync(cancellationToken));

        [HttpGet("GetById/{id:int}")]
        public async Task<ActionResult<HouseDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _houseService.GetByIdAsync(id, cancellationToken));

        [HttpPost]
        [HasPermission(PermissionKeys.HousesManage)]
        public async Task<ActionResult<HouseDto>> InsertHouse(SaveHouseRequest request, CancellationToken cancellationToken)
            => Ok(await _houseService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}")]
        [HasPermission(PermissionKeys.HousesManage)]
        public async Task<ActionResult<HouseDto>> UpdateHouse(int id, SaveHouseRequest request, CancellationToken cancellationToken)
            => Ok(await _houseService.UpdateAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(PermissionKeys.HousesManage)]
        public async Task<IActionResult> DeleteHouse(int id, CancellationToken cancellationToken)
        {
            await _houseService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
