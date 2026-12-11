namespace EnergyManagementApi.Common.Model
{
    public class TariffRate
    {
        public int RateId { get; set; }
        public int TariffId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public byte StartHour { get; set; }
        public byte EndHour { get; set; }
        public decimal PricePerKwh { get; set; }

        public Tariff? Tariff { get; set; }
    }
}
