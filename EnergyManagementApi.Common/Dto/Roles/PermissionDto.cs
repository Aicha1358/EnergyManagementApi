namespace EnergyManagementApi.Common.Dto.Roles
{
    public class PermissionDto
    {
        public int PermissionId { get; set; }
        public string PermissionKey { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
