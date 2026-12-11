using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Exceptions;

namespace EnergyManagementApi.Authorization
{
    public class HttpCurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpCurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public int UserId
        {
            get
            {
                var value = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                return int.TryParse(value, out var userId)
                    ? userId
                    : throw new AuthenticationFailedException("The request is not authenticated.");
            }
        }

        public bool HasPermission(string permissionKey)
            => Principal?.HasClaim(PermissionKeys.ClaimType, permissionKey) == true;
    }
}
