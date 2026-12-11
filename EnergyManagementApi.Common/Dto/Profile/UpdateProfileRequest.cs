namespace EnergyManagementApi.Common.Dto.Profile
{
    public class UpdateProfileRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool EmailNotifications { get; set; }
    }
}
