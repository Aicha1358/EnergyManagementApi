using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class PermissionService : IPermissionService
    {
        private readonly IGenericRepository<RolePermission> _rolePermissionRepository;

        public PermissionService(IGenericRepository<RolePermission> rolePermissionRepository)
        {
            _rolePermissionRepository = rolePermissionRepository;
        }

        public async Task<IReadOnlyList<string>> GetPermissionKeysAsync(int roleId, CancellationToken cancellationToken = default)
        {
            var rolePermissions = await _rolePermissionRepository.GetWhere(p => p.RoleId == roleId, p => p.Permission);
            return rolePermissions
                .Where(p => p.Permission is not null)
                .Select(p => p.Permission!.PermissionKey)
                .OrderBy(key => key)
                .ToList();
        }
    }
}
