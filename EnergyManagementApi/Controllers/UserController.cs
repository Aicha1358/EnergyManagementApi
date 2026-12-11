using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Users;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(PermissionKeys.UsersManage)]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet("GetAll")]
        public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll([FromQuery] UserFilter filter, CancellationToken cancellationToken)
            => Ok(await _userService.GetAllAsync(filter, cancellationToken));

        [HttpGet("GetById/{id:int}")]
        public async Task<ActionResult<UserDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _userService.GetByIdAsync(id, cancellationToken));

        [HttpPost]
        public async Task<ActionResult<UserDto>> InsertUser(CreateUserRequest request, CancellationToken cancellationToken)
            => Ok(await _userService.CreateAsync(request, cancellationToken));

        [HttpPut("{id:int}/Status")]
        public async Task<ActionResult<UserDto>> UpdateStatus(int id, UpdateUserStatusRequest request, CancellationToken cancellationToken)
            => Ok(await _userService.SetStatusAsync(id, request, cancellationToken));

        [HttpPut("{id:int}/Role")]
        [HasPermission(PermissionKeys.RolesManage)]
        public async Task<ActionResult<UserDto>> UpdateRole(int id, UpdateUserRoleRequest request, CancellationToken cancellationToken)
            => Ok(await _userService.SetRoleAsync(id, request, cancellationToken));
    }
}
