namespace EnergyManagementApi.Common.Dto.Detection
{
    /// <summary>Loads measured on outlets with no registered appliance, with the catalogue models they may be.</summary>
    public class DetectionDto
    {
        public int HouseId { get; set; }
        public int SimulationId { get; set; }
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public IReadOnlyList<OutletDetectionDto> Outlets { get; set; } = Array.Empty<OutletDetectionDto>();
    }

    public class OutletDetectionDto
    {
        public int OutletId { get; set; }
        public string OutletName { get; set; } = string.Empty;
        public string? RoomName { get; set; }
        /// <summary>An appliance registered on the outlet now, if any (it was not there when the loads were measured).</summary>
        public string? CurrentDeviceName { get; set; }
        public IReadOnlyList<DetectedLoadDto> Loads { get; set; } = Array.Empty<DetectedLoadDto>();
    }

    /// <summary>Days on which the outlet drew about the same power, grouped by their most likely appliance.</summary>
    public class DetectedLoadDto
    {
        public decimal AvgPowerW { get; set; }
        public decimal MinPowerW { get; set; }
        public decimal MaxPowerW { get; set; }
        public int Days { get; set; }
        public decimal TotalKwh { get; set; }
        public DateOnly FirstSeen { get; set; }
        public DateOnly LastSeen { get; set; }
        /// <summary>True when no catalogue model draws this power ("Unidentified load").</summary>
        public bool IsUnidentified { get; set; }
        /// <summary>Best matches first; score = 1 - |measured - typical| / typical.</summary>
        public IReadOnlyList<DetectionCandidateDto> Candidates { get; set; } = Array.Empty<DetectionCandidateDto>();
    }

    public class DetectionCandidateDto
    {
        public int TemplateId { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public int TypicalPowerW { get; set; }
        public int MinPowerW { get; set; }
        public int MaxPowerW { get; set; }
        public decimal Score { get; set; }
    }
}
