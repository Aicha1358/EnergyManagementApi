namespace EnergyManagementApi.Common.Model
{
    public class WeatherData
    {
        public int WeatherId { get; set; }
        public string City { get; set; } = string.Empty;
        public DateOnly RecordDate { get; set; }
        public decimal AvgTempC { get; set; }
        public decimal MinTempC { get; set; }
        public decimal MaxTempC { get; set; }
    }
}
