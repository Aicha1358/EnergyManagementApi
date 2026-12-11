namespace EnergyManagementApi.Business.Interfaces
{
    /// <summary>
    /// The signed-in user of the current request. Implemented by the API layer so business code never touches HttpContext.
    /// </summary>
    public interface ICurrentUserService
    {
        bool IsAuthenticated { get; }
        int UserId { get; }
        bool HasPermission(string permissionKey);
    }
}
