namespace EnergyManagementApi.Common.Model
{
    public class Tariff
    {
        public int TariffId { get; set; }
        public string TariffName { get; set; } = string.Empty;
        public string? Description { get; set; }

        public ICollection<TariffRate> TariffRates { get; set; } = new List<TariffRate>();
    }
}
