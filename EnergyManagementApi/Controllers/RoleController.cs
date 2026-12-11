using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Roles;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.RolesManage)]
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        [HttpGet("GetAll")]
        public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _roleService.GetAllAsync(cancellationToken));

        [HttpGet("GetPermissions")]
        public async Task<ActionResult<IReadOnlyList<PermissionDto>>> GetPermissions(CancellationToken cancellationToken)
            => Ok(await _roleService.GetPermissionsAsync(cancellationToken));

        [HttpPost]
        public async Task<ActionResult<RoleDto>> InsertRole(CreateRoleRequest request, CancellationToken cancellationToken)
            => Ok(await _roleService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}/Permissions")]
        public async Task<ActionResult<RoleDto>> UpdatePermissions(int id, UpdateRolePermissionsRequest request, CancellationToken cancellationToken)
            => Ok(await _roleService.UpdatePermissionsAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteRole(int id, CancellationToken cancellationToken)
        {
            await _roleService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
