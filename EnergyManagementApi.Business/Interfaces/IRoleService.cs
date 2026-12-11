using EnergyManagementApi.Common.Dto.Roles;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IRoleService
    {
        Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default);
        Task<RoleDto> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
        Task<RoleDto> UpdatePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int roleId, CancellationToken cancellationToken = default);
    }
}
