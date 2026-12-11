namespace EnergyManagementApi.Common.Dto.Recommendations
{
    public class RecommendationListDto
    {
        public int HouseId { get; set; }

        /// <summary>Monthly saving if every pending recommendation were applied.</summary>
        public decimal PendingSavingKwh { get; set; }
        public decimal PendingSavingTl { get; set; }

        /// <summary>Monthly saving of the recommendations the user applied.</summary>
        public decimal AppliedSavingKwh { get; set; }
        public decimal AppliedSavingTl { get; set; }
        public IReadOnlyList<RecommendationDto> Items { get; set; } = Array.Empty<RecommendationDto>();
    }
}
