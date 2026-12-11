namespace EnergyManagementApi.Common.Dto.Simulations
{
    public class DailyConsumptionDto
    {
        public DateOnly Date { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal TotalCostTl { get; set; }
    }
}
