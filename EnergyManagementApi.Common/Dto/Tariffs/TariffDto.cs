namespace EnergyManagementApi.Common.Dto.Tariffs
{
    public class TariffDto
    {
        public int TariffId { get; set; }
        public string TariffName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public IReadOnlyList<TariffRateDto> Rates { get; set; } = Array.Empty<TariffRateDto>();
    }
}
