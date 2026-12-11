namespace EnergyManagementApi.Common.Dto.Roles
{
    public class RoleDto
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public int UserCount { get; set; }
        public IReadOnlyList<string> PermissionKeys { get; set; } = Array.Empty<string>();
    }
}
