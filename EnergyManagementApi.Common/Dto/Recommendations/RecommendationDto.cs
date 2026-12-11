using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Recommendations
{
    public class RecommendationDto
    {
        public int RecommendationId { get; set; }
        public int HouseId { get; set; }
        public int? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public int? OutletId { get; set; }
        public RecommendationType RecType { get; set; }
        public string Message { get; set; } = string.Empty;

        /// <summary>Monthly saving.</summary>
        public decimal EstSavingKwh { get; set; }
        public decimal EstSavingTl { get; set; }
        public RecommendationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
