namespace EnergyManagementApi.Business.Interfaces
{
    public interface IPermissionService
    {
        Task<IReadOnlyList<string>> GetPermissionKeysAsync(int roleId, CancellationToken cancellationToken = default);
    }
}
