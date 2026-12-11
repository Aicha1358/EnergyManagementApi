using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Room
    {
        public int RoomId { get; set; }
        public int HouseId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public RoomType RoomType { get; set; }
        public byte FloorNo { get; set; }

        // Position and size are stored as percentages of the floor plan (0-100).
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }

        public House? House { get; set; }
        public ICollection<Outlet> Outlets { get; set; } = new List<Outlet>();
    }
}
