namespace EnergyManagementApi.Common.Settings
{
    public class TokenOptions
    {
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string SecurityKey { get; set; } = string.Empty;
        public int AccessTokenExpirationMinutes { get; set; } = 60;
    }
}
