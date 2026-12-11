using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Recommendation
    {
        public int RecommendationId { get; set; }
        public int HouseId { get; set; }
        public int? DeviceId { get; set; }
        public int? OutletId { get; set; }
        public RecommendationType RecType { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal EstSavingKwh { get; set; }
        public decimal EstSavingTl { get; set; }
        public RecommendationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
        public Device? Device { get; set; }
        public Outlet? Outlet { get; set; }
    }
}
