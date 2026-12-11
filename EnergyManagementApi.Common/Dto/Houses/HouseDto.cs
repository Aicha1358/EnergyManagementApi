using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Houses
{
    public class HouseDto
    {
        public int HouseId { get; set; }
        public int UserId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public int TariffId { get; set; }
        public string TariffName { get; set; } = string.Empty;
        public string HouseName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Address { get; set; }
        public decimal AreaM2 { get; set; }
        public byte ResidentCount { get; set; }
        public HouseType HouseType { get; set; }
        public HeatingType HeatingType { get; set; }
        public int RoomCount { get; set; }
        public int DeviceCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
