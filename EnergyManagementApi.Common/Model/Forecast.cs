using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Forecast
    {
        public int ForecastId { get; set; }
        public int HouseId { get; set; }
        public DateOnly ForecastDate { get; set; }
        public decimal PredictedKwh { get; set; }
        public decimal PredictedCostTl { get; set; }
        public decimal? ActualKwh { get; set; }
        public ForecastMethod Method { get; set; }
        public DateTime CreatedAt { get; set; }

        public House? House { get; set; }
    }
}
