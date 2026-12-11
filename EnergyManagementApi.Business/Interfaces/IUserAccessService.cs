namespace EnergyManagementApi.Business.Interfaces
{
    public record UserAccess(string RoleName, IReadOnlyList<string> PermissionKeys);

    /// <summary>
    /// Current access of a user, read from the database on each request so that deactivation and
    /// role/permission changes take effect immediately instead of when the token expires.
    /// </summary>
    public interface IUserAccessService
    {
        /// <returns>Null when the user no longer exists or is deactivated.</returns>
        Task<UserAccess?> GetActiveUserAccessAsync(int userId, CancellationToken cancellationToken = default);
    }
}
