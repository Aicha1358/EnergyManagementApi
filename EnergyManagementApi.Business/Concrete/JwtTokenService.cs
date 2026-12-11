using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.Common.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EnergyManagementApi.Business.Concrete
{
    public class JwtTokenService : ITokenService
    {
        private readonly TokenOptions _tokenOptions;
        private readonly TimeProvider _timeProvider;

        public JwtTokenService(IOptions<TokenOptions> tokenOptions, TimeProvider timeProvider)
        {
            _tokenOptions = tokenOptions.Value;
            _timeProvider = timeProvider;
        }

        public (string AccessToken, DateTime ExpiresAt) CreateAccessToken(User user, string roleName, IEnumerable<string> permissionKeys)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expiresAt = now.AddMinutes(_tokenOptions.AccessTokenExpirationMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(JwtRegisteredClaimNames.Name, user.FullName),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(ClaimTypes.Role, roleName)
            };
            claims.AddRange(permissionKeys.Select(key => new Claim(PermissionKeys.ClaimType, key)));

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokenOptions.SecurityKey));
            var token = new JwtSecurityToken(
                issuer: _tokenOptions.Issuer,
                audience: _tokenOptions.Audience,
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }
    }
}
