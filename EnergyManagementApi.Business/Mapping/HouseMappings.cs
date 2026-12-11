using EnergyManagementApi.Common.Dto.Houses;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Mapping
{
    public static class HouseMappings
    {
        public static HouseDto ToDto(this House house, int roomCount = 0, int deviceCount = 0) => new()
        {
            HouseId = house.HouseId,
            UserId = house.UserId,
            OwnerName = house.User?.FullName ?? string.Empty,
            TariffId = house.TariffId,
            TariffName = house.Tariff?.TariffName ?? string.Empty,
            HouseName = house.HouseName,
            City = house.City,
            Address = house.Address,
            AreaM2 = house.AreaM2,
            ResidentCount = house.ResidentCount,
            HouseType = house.HouseType,
            HeatingType = house.HeatingType,
            RoomCount = roomCount,
            DeviceCount = deviceCount,
            CreatedAt = house.CreatedAt
        };

        public static void ApplyFrom(this House house, SaveHouseRequest request)
        {
            house.HouseName = request.HouseName.Trim();
            house.City = request.City.Trim();
            house.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
            house.AreaM2 = request.AreaM2;
            house.ResidentCount = request.ResidentCount;
            house.HouseType = request.HouseType;
            house.HeatingType = request.HeatingType;
            house.TariffId = request.TariffId;
        }
    }
}
