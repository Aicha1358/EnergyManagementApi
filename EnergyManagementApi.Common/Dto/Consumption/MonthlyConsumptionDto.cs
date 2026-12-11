namespace EnergyManagementApi.Common.Dto.Consumption
{
    public class MonthlyConsumptionDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int DaysCovered { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal TotalCostTl { get; set; }
    }
}
