using Microsoft.AspNetCore.Authorization;

namespace EnergyManagementApi.Authorization
{
    /// <summary>
    /// Requires the caller's token to carry the given permission claim, e.g. [HasPermission(PermissionKeys.HousesManage)].
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class HasPermissionAttribute : AuthorizeAttribute
    {
        public const string PolicyPrefix = "Permission:";

        public HasPermissionAttribute(string permissionKey) : base(PolicyPrefix + permissionKey)
        {
        }
    }
}
