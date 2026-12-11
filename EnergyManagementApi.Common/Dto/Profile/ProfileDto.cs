namespace EnergyManagementApi.Common.Dto.Profile
{
    public class ProfileDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool EmailNotifications { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public IReadOnlyList<ProfileHouseDto> Houses { get; set; } = Array.Empty<ProfileHouseDto>();
    }
}
