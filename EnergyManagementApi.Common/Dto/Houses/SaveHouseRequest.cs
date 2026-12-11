using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Houses
{
    /// <summary>Body for both creating and updating a house.</summary>
    public class SaveHouseRequest
    {
        public string HouseName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Address { get; set; }
        public decimal AreaM2 { get; set; }
        public byte ResidentCount { get; set; }
        public HouseType HouseType { get; set; }
        public HeatingType HeatingType { get; set; }
        public int TariffId { get; set; }
    }
}
