using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class House
    {
        public int HouseId { get; set; }
        public int UserId { get; set; }
        public int TariffId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Address { get; set; }
        public decimal AreaM2 { get; set; }
        public byte ResidentCount { get; set; }
        public HouseType HouseType { get; set; }
        public HeatingType HeatingType { get; set; }
        public DateTime CreatedAt { get; set; }

        public User? User { get; set; }
        public Tariff? Tariff { get; set; }
        public ICollection<Room> Rooms { get; set; } = new List<Room>();
        public ICollection<Device> Devices { get; set; } = new List<Device>();
    }
}
