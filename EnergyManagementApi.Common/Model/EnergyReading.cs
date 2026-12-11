namespace EnergyManagementApi.Common.Model
{
    public class EnergyReading
    {
        public long ReadingId { get; set; }
        public int SimulationId { get; set; }
        public int OutletId { get; set; }

        // Null when the load on a free outlet could not be identified ("Unidentified load").
        public int? DeviceId { get; set; }
        public DateTime ReadingTime { get; set; }
        public decimal ActiveKwh { get; set; }
        public decimal StandbyKwh { get; set; }
        public decimal TotalKwh { get; set; }
        /// <summary>Power drawn while running in this hour (W), as a smart plug reports it; standby power if it only idled.</summary>
        public decimal AvgPowerW { get; set; }
        public decimal CostTl { get; set; }

        public Simulation? Simulation { get; set; }
        public Outlet? Outlet { get; set; }
        public Device? Device { get; set; }
    }
}
