using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class AdminLockoutGuard : IAdminLockoutGuard
    {
        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<RolePermission> _rolePermissionRepository;

        public AdminLockoutGuard(IGenericRepository<User> userRepository, IGenericRepository<RolePermission> rolePermissionRepository)
        {
            _userRepository = userRepository;
            _rolePermissionRepository = rolePermissionRepository;
        }

        public async Task EnsureAnotherAdminRemainsAsync(int? excludedUserId, int? roleLosingAccessId, CancellationToken cancellationToken = default)
        {
            var adminRoleIds = (await GetRoleIdsWithRoleManagementAsync())
                .Where(id => id != roleLosingAccessId)
                .ToList();

            var remaining = await _userRepository.CountAsync(
                p => p.IsActive && adminRoleIds.Contains(p.RoleId) && p.UserId != excludedUserId, cancellationToken);

            if (remaining == 0)
            {
                throw new BusinessRuleException("This change would leave no active user who can manage roles.");
            }
        }

        public async Task<bool> RoleCanManageRolesAsync(int roleId, CancellationToken cancellationToken = default)
            => (await GetRoleIdsWithRoleManagementAsync()).Contains(roleId);

        private async Task<List<int>> GetRoleIdsWithRoleManagementAsync()
            => (await _rolePermissionRepository.GetWhere(p => p.Permission!.PermissionKey == PermissionKeys.RolesManage))
                .Select(p => p.RoleId).Distinct().ToList();
    }
}
