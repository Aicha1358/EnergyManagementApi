using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Rooms
{
    public class UpdateRoomRequest
    {
        public string RoomName { get; set; } = string.Empty;
        public RoomType RoomType { get; set; }
        public byte FloorNo { get; set; }

        /// <summary>Position and size as percentages (0-100) of the floor plan.</summary>
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }
    }
}
