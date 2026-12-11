namespace EnergyManagementApi.Common.Dto.Auth
{
    public class AuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public CurrentUserDto User { get; set; } = new();
    }
}
