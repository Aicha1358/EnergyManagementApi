using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.HeatMap
{
    public class HeatMapRoomDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public RoomType RoomType { get; set; }
        public byte FloorNo { get; set; }
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }

        public decimal TotalKwh { get; set; }
        public decimal CostTl { get; set; }
        public decimal SharePercent { get; set; }

        /// <summary>0 (green, least) to 1 (red, the room that uses most).</summary>
        public decimal Intensity { get; set; }
        public decimal? ChangePercent { get; set; }
    }
}
