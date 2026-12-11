using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface ITokenService
    {
        (string AccessToken, DateTime ExpiresAt) CreateAccessToken(User user, string roleName, IEnumerable<string> permissionKeys);
    }
}
