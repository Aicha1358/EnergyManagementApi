using EnergyManagementApi.Common.Dto.Consumption;

namespace EnergyManagementApi.Common.Dto.HeatMap
{
    /// <summary>Side panel opened by clicking a room on the heat map.</summary>
    public class RoomConsumptionDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public int SimulationId { get; set; }
        public DateOnly MonthStart { get; set; }
        public DateOnly AsOf { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal CostTl { get; set; }
        public decimal? PreviousMonthKwh { get; set; }
        public decimal? ChangePercent { get; set; }
        public IReadOnlyList<ApplianceConsumptionDto> Appliances { get; set; } = Array.Empty<ApplianceConsumptionDto>();

        /// <summary>Pending recommendations for this room's appliances and outlets.</summary>
        public IReadOnlyList<RoomRecommendationDto> Recommendations { get; set; } = Array.Empty<RoomRecommendationDto>();
    }
}
