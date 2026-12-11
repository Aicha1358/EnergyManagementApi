namespace EnergyManagementApi.Common.Settings
{
    /// <summary>
    /// First admin account, created at startup when no admin exists. Keep the password in user-secrets, not in appsettings.
    /// </summary>
    public class AdminSeedOptions
    {
        public string FullName { get; set; } = "System Admin";
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
