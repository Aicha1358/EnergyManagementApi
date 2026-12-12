using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Reports
{
    /// <summary>Rooms, appliances and costs of a house over a period: the content of the printable report.</summary>
    public class ReportDto
    {
        public int HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Address { get; set; }
        public decimal AreaM2 { get; set; }
        public byte ResidentCount { get; set; }
        public HouseType HouseType { get; set; }
        public HeatingType HeatingType { get; set; }
        public string TariffName { get; set; } = string.Empty;

        public int SimulationId { get; set; }
        public ScenarioType Scenario { get; set; }
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public int Days { get; set; }
        public DateTime GeneratedAt { get; set; }

        public decimal TotalKwh { get; set; }
        public decimal TotalCostTl { get; set; }
        public decimal StandbyKwh { get; set; }
        public decimal DailyAverageKwh { get; set; }
        public decimal DailyAverageCostTl { get; set; }
        public decimal KwhPerM2 { get; set; }

        public IReadOnlyList<ReportRoomDto> Rooms { get; set; } = Array.Empty<ReportRoomDto>();
        public IReadOnlyList<ReportApplianceDto> Appliances { get; set; } = Array.Empty<ReportApplianceDto>();
        public IReadOnlyList<ReportMonthDto> Months { get; set; } = Array.Empty<ReportMonthDto>();
        public IReadOnlyList<ReportRecommendationDto> Recommendations { get; set; } = Array.Empty<ReportRecommendationDto>();
    }

    public class ReportRoomDto
    {
        public int? RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public RoomType? RoomType { get; set; }
        public int ApplianceCount { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal CostTl { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class ReportApplianceDto
    {
        public int? DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public string? RoomName { get; set; }
        public string? EnergyClass { get; set; }
        public int? RatedPowerW { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal StandbyKwh { get; set; }
        public decimal CostTl { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class ReportMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Days { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal CostTl { get; set; }
        /// <summary>The month's goal, when one was set.</summary>
        public decimal? GoalKwh { get; set; }
        public decimal? GoalCostTl { get; set; }
    }

    public class ReportRecommendationDto
    {
        public RecommendationType RecType { get; set; }
        public RecommendationStatus Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal EstSavingKwh { get; set; }
        public decimal EstSavingTl { get; set; }
    }
}
