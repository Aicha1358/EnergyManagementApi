using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Overview
{
    /// <summary>The admin's view of the whole system.</summary>
    public class SystemOverviewDto
    {
        public int UserCount { get; set; }
        public int ActiveUserCount { get; set; }
        public int NewUsersLast30Days { get; set; }
        public IReadOnlyList<NamedCountDto> UsersByRole { get; set; } = Array.Empty<NamedCountDto>();

        public int HouseCount { get; set; }
        public IReadOnlyList<NamedCountDto> HousesByCity { get; set; } = Array.Empty<NamedCountDto>();
        public int RoomCount { get; set; }
        public int OutletCount { get; set; }
        public int ApplianceCount { get; set; }
        public int CatalogueModelCount { get; set; }

        public int SimulationCount { get; set; }
        public int CompletedSimulationCount { get; set; }
        public int FailedSimulationCount { get; set; }
        public long ReadingCount { get; set; }
        public decimal SimulatedKwh { get; set; }

        public int PendingRecommendationCount { get; set; }
        public int AppliedRecommendationCount { get; set; }
        public decimal AppliedSavingTl { get; set; }
        public int SavedScenarioCount { get; set; }
        public int AlertCount { get; set; }
        public int UnreadAlertCount { get; set; }

        public IReadOnlyList<RecentUserDto> RecentUsers { get; set; } = Array.Empty<RecentUserDto>();
        public IReadOnlyList<RecentSimulationDto> RecentSimulations { get; set; } = Array.Empty<RecentSimulationDto>();
    }

    public class NamedCountDto
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class RecentUserDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    public class RecentSimulationDto
    {
        public int SimulationId { get; set; }
        public int HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public ScenarioType Scenario { get; set; }
        public SimulationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Anonymous figures for the public home page (no personal data).</summary>
    public class HomeStatsDto
    {
        public int HouseCount { get; set; }
        public int CityCount { get; set; }
        public int ApplianceCount { get; set; }
        public int CatalogueModelCount { get; set; }
        public int SimulationCount { get; set; }
        public decimal SimulatedKwh { get; set; }
        public int RecommendationCount { get; set; }
        public decimal AppliedSavingTl { get; set; }
    }
}
