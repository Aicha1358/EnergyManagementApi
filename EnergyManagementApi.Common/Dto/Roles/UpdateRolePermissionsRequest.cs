namespace EnergyManagementApi.Common.Dto.Roles
{
    /// <summary>Replaces the role's permissions with exactly this list.</summary>
    public class UpdateRolePermissionsRequest
    {
        public List<string> PermissionKeys { get; set; } = new();
    }
}
