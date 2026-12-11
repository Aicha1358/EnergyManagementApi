using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Roles;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class RoleService : IRoleService
    {
        // Built-in roles: Admin runs the system, Homeowner is given to self-registered users.
        private static readonly string[] BuiltInRoles = { RoleNames.Admin, RoleNames.Homeowner };

        private readonly IGenericRepository<Role> _roleRepository;
        private readonly IGenericRepository<Permission> _permissionRepository;
        private readonly IGenericRepository<RolePermission> _rolePermissionRepository;
        private readonly IGenericRepository<User> _userRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IAdminLockoutGuard _adminLockoutGuard;
        private readonly IValidator<CreateRoleRequest> _createValidator;
        private readonly IValidator<UpdateRolePermissionsRequest> _updateValidator;

        public RoleService(
            IGenericRepository<Role> roleRepository,
            IGenericRepository<Permission> permissionRepository,
            IGenericRepository<RolePermission> rolePermissionRepository,
            IGenericRepository<User> userRepository,
            ICurrentUserService currentUserService,
            IAdminLockoutGuard adminLockoutGuard,
            IValidator<CreateRoleRequest> createValidator,
            IValidator<UpdateRolePermissionsRequest> updateValidator)
        {
            _roleRepository = roleRepository;
            _permissionRepository = permissionRepository;
            _rolePermissionRepository = rolePermissionRepository;
            _userRepository = userRepository;
            _currentUserService = currentUserService;
            _adminLockoutGuard = adminLockoutGuard;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        public async Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var roles = await _roleRepository.GetAllAsync(cancellationToken);
            return await ToDtosAsync(roles);
        }

        public async Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default)
            => (await _permissionRepository.GetAllAsync(cancellationToken))
                .OrderBy(p => p.PermissionId)
                .Select(p => new PermissionDto { PermissionId = p.PermissionId, PermissionKey = p.PermissionKey, Description = p.Description })
                .ToList();

        public async Task<RoleDto> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
        {
            await _createValidator.EnsureValidAsync(request, cancellationToken);

            var roleName = request.RoleName.Trim();
            if (await _roleRepository.AnyAsync(p => p.RoleName == roleName, cancellationToken))
            {
                throw new ConflictException("A role with this name already exists.");
            }
            var permissions = await ResolvePermissionsAsync(request.PermissionKeys);

            var role = new Role { RoleName = roleName };
            await _roleRepository.InsertAsync(role, cancellationToken);
            if (permissions.Count > 0)
            {
                await _rolePermissionRepository.AddRangeAsync(
                    permissions.Select(p => new RolePermission { RoleId = role.RoleId, PermissionId = p.PermissionId }), cancellationToken);
            }
            return (await ToDtosAsync(new[] { role }))[0];
        }

        public async Task<RoleDto> UpdatePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken cancellationToken = default)
        {
            await _updateValidator.EnsureValidAsync(request, cancellationToken);
            var role = await FindRoleAsync(roleId);
            var permissions = await ResolvePermissionsAsync(request.PermissionKeys);

            var losesRoleManagement = await _adminLockoutGuard.RoleCanManageRolesAsync(roleId, cancellationToken)
                && permissions.All(p => p.PermissionKey != PermissionKeys.RolesManage);
            if (losesRoleManagement)
            {
                var currentUser = await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == _currentUserService.UserId);
                if (currentUser?.RoleId == roleId)
                {
                    throw new BusinessRuleException("You cannot remove role management from your own role.");
                }
                await _adminLockoutGuard.EnsureAnotherAdminRemainsAsync(null, roleId, cancellationToken);
            }

            var current = (await _rolePermissionRepository.GetWhere(p => p.RoleId == roleId)).ToList();
            var wantedIds = permissions.Select(p => p.PermissionId).ToHashSet();
            var toRemove = current.Where(rp => !wantedIds.Contains(rp.PermissionId)).ToList();
            var toAdd = wantedIds.Except(current.Select(rp => rp.PermissionId))
                .Select(id => new RolePermission { RoleId = roleId, PermissionId = id })
                .ToList();

            if (toRemove.Count > 0)
            {
                await _rolePermissionRepository.DeleteRangeAsync(toRemove, cancellationToken);
            }
            if (toAdd.Count > 0)
            {
                await _rolePermissionRepository.AddRangeAsync(toAdd, cancellationToken);
            }
            return (await ToDtosAsync(new[] { role }))[0];
        }

        public async Task DeleteAsync(int roleId, CancellationToken cancellationToken = default)
        {
            var role = await FindRoleAsync(roleId);
            if (BuiltInRoles.Contains(role.RoleName))
            {
                throw new BusinessRuleException($"The built-in role '{role.RoleName}' cannot be deleted.");
            }
            if (await _userRepository.AnyAsync(p => p.RoleId == roleId, cancellationToken))
            {
                throw new ConflictException("The role still has users. Move them to another role first.");
            }
            await _roleRepository.DeleteRangeAsync(new[] { role }, cancellationToken);
        }

        private async Task<Role> FindRoleAsync(int roleId)
            => await _roleRepository.GetFirstOrDefaultAsync(p => p.RoleId == roleId)
               ?? throw new NotFoundException("Role not found.");

        private async Task<List<Permission>> ResolvePermissionsAsync(IEnumerable<string> keys)
        {
            var wanted = keys.Select(k => k.Trim()).Where(k => k.Length > 0).Distinct().ToList();
            var found = (await _permissionRepository.GetWhere(p => wanted.Contains(p.PermissionKey))).ToList();
            var unknown = wanted.Except(found.Select(p => p.PermissionKey)).ToList();
            if (unknown.Count > 0)
            {
                throw new BusinessRuleException($"Unknown permissions: {string.Join(", ", unknown)}.");
            }
            return found;
        }

        private async Task<IReadOnlyList<RoleDto>> ToDtosAsync(IEnumerable<Role> roles)
        {
            var roleList = roles.OrderBy(r => r.RoleId).ToList();
            var ids = roleList.Select(r => r.RoleId).ToList();
            var rolePermissions = await _rolePermissionRepository.GetWhere(p => ids.Contains(p.RoleId), p => p.Permission);
            var users = await _userRepository.GetWhere(p => ids.Contains(p.RoleId));

            return roleList.Select(r => new RoleDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName,
                UserCount = users.Count(u => u.RoleId == r.RoleId),
                PermissionKeys = rolePermissions.Where(rp => rp.RoleId == r.RoleId && rp.Permission != null)
                    .Select(rp => rp.Permission!.PermissionKey).OrderBy(k => k).ToList()
            }).ToList();
        }
    }
}
