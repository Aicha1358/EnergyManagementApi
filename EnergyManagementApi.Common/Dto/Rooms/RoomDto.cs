using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Rooms
{
    public class RoomDto
    {
        public int RoomId { get; set; }
        public int HouseId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public RoomType RoomType { get; set; }
        public byte FloorNo { get; set; }
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }
        public int OutletCount { get; set; }
    }
}
