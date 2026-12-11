namespace EnergyManagementApi.Common.Dto.Roles
{
    public class CreateRoleRequest
    {
        public string RoleName { get; set; } = string.Empty;
        public List<string> PermissionKeys { get; set; } = new();
    }
}
