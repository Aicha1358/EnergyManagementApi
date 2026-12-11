using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Alert
    {
        public int AlertId { get; set; }
        public int HouseId { get; set; }
        public int? OutletId { get; set; }
        public AlertType AlertType { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public bool EmailSent { get; set; }
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
        public Outlet? Outlet { get; set; }
    }
}
