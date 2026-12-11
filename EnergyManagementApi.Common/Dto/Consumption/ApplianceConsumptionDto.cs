namespace EnergyManagementApi.Common.Dto.Consumption
{
    /// <summary>Consumption of one appliance, or of all unidentified loads together when DeviceId is null.</summary>
    public class ApplianceConsumptionDto
    {
        public int? DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public int? RoomId { get; set; }
        public string? RoomName { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal StandbyKwh { get; set; }
        public decimal CostTl { get; set; }
        public decimal SharePercent { get; set; }

        /// <summary>Change of average daily use from the previous month; null when that month has no data.</summary>
        public decimal? ChangePercent { get; set; }
    }
}
