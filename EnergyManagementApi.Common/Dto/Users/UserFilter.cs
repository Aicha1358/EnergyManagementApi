namespace EnergyManagementApi.Common.Dto.Users
{
    public class UserFilter
    {
        /// <summary>Matches name, email or phone (contains).</summary>
        public string? Search { get; set; }
        public int? RoleId { get; set; }
        public bool? IsActive { get; set; }
    }
}
