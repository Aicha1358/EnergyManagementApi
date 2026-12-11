using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Alerts
{
    public class AlertDto
    {
        public int AlertId { get; set; }
        public int HouseId { get; set; }
        public int? OutletId { get; set; }
        public string? OutletName { get; set; }
        public AlertType AlertType { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public bool EmailSent { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AlertListDto
    {
        public int HouseId { get; set; }
        public int UnreadCount { get; set; }
        public IReadOnlyList<AlertDto> Items { get; set; } = Array.Empty<AlertDto>();
    }
}
