using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class OutletConnection
    {
        public int ConnectionId { get; set; }
        public int OutletId { get; set; }
        public int DeviceId { get; set; }
        public DateTime PluggedAt { get; set; }
        public DateTime? UnpluggedAt { get; set; }
        public DetectionMethod Detection { get; set; }
        public decimal? Confidence { get; set; }
        public bool IsConfirmed { get; set; }

        public Outlet? Outlet { get; set; }
        public Device? Device { get; set; }
    }
}
