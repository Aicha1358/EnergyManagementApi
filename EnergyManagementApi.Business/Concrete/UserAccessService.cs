using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class UserAccessService : IUserAccessService
    {
        private readonly IGenericRepository<User> _userRepository;
        private readonly IPermissionService _permissionService;

        public UserAccessService(IGenericRepository<User> userRepository, IPermissionService permissionService)
        {
            _userRepository = userRepository;
            _permissionService = permissionService;
        }

        public async Task<UserAccess?> GetActiveUserAccessAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == userId, p => p.Role);
            if (user is null || !user.IsActive)
            {
                return null;
            }

            var permissions = await _permissionService.GetPermissionKeysAsync(user.RoleId, cancellationToken);
            return new UserAccess(user.Role?.RoleName ?? string.Empty, permissions);
        }
    }
}
