namespace EnergyManagementApi.Business.Interfaces
{
    /// <summary>
    /// Prevents changes that would leave nobody able to manage roles (an active user whose role has roles.manage).
    /// </summary>
    public interface IAdminLockoutGuard
    {
        /// <param name="excludedUserId">A user who is about to lose admin rights (deactivated or moved to another role).</param>
        /// <param name="roleLosingAccessId">A role that is about to lose the roles.manage permission.</param>
        Task EnsureAnotherAdminRemainsAsync(int? excludedUserId, int? roleLosingAccessId, CancellationToken cancellationToken = default);

        Task<bool> RoleCanManageRolesAsync(int roleId, CancellationToken cancellationToken = default);
    }
}
