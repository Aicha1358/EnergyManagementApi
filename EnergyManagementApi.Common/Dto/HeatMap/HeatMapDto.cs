namespace EnergyManagementApi.Common.Dto.HeatMap
{
    public class HeatMapDto
    {
        public int HouseId { get; set; }
        public int SimulationId { get; set; }

        /// <summary>The month shown, from its first covered day to AsOf.</summary>
        public DateOnly MonthStart { get; set; }
        public DateOnly AsOf { get; set; }
        public bool HasPreviousMonth { get; set; }

        public decimal TotalKwh { get; set; }
        public decimal TotalCostTl { get; set; }

        /// <summary>Unidentified loads and outlets in no room are part of the total but of no room.</summary>
        public decimal UnassignedKwh { get; set; }
        public IReadOnlyList<HeatMapRoomDto> Rooms { get; set; } = Array.Empty<HeatMapRoomDto>();
    }
}
