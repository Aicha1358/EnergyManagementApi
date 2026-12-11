namespace EnergyManagementApi.Common.Model
{
    public class User
    {
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public bool EmailNotifications { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }

        public Role? Role { get; set; }
        public ICollection<House> Houses { get; set; } = new List<House>();
        public ICollection<PasswordReset> PasswordResets { get; set; } = new List<PasswordReset>();
    }
}
