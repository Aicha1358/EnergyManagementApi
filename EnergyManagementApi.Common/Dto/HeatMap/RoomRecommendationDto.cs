using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.HeatMap
{
    public class RoomRecommendationDto
    {
        public int RecommendationId { get; set; }
        public int? DeviceId { get; set; }
        public RecommendationType RecType { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal EstSavingKwh { get; set; }
        public decimal EstSavingTl { get; set; }
    }
}
