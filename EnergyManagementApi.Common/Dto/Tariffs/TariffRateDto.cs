namespace EnergyManagementApi.Common.Dto.Tariffs
{
    public class TariffRateDto
    {
        public int RateId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public byte StartHour { get; set; }
        public byte EndHour { get; set; }
        public decimal PricePerKwh { get; set; }
    }
}
