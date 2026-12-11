using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace EnergyManagementApi.Authorization
{
    /// <summary>
    /// Runs after a token's signature and lifetime are valid. Rejects tokens of deactivated or deleted users and
    /// replaces the role/permission claims with the current ones, so admin changes apply on the next request.
    /// </summary>
    public static class TokenValidatedHandler
    {
        public static async Task OnTokenValidatedAsync(TokenValidatedContext context)
        {
            var subject = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!int.TryParse(subject, out var userId) || context.Principal?.Identity is not ClaimsIdentity identity)
            {
                context.Fail("The token has no valid subject.");
                return;
            }

            var userAccessService = context.HttpContext.RequestServices.GetRequiredService<IUserAccessService>();
            var access = await userAccessService.GetActiveUserAccessAsync(userId, context.HttpContext.RequestAborted);
            if (access is null)
            {
                context.Fail("The account is deactivated or no longer exists.");
                return;
            }

            foreach (var claim in identity.FindAll(c => c.Type == PermissionKeys.ClaimType || c.Type == identity.RoleClaimType).ToList())
            {
                identity.RemoveClaim(claim);
            }
            identity.AddClaim(new Claim(identity.RoleClaimType, access.RoleName));
            foreach (var key in access.PermissionKeys)
            {
                identity.AddClaim(new Claim(PermissionKeys.ClaimType, key));
            }
        }
    }
}
