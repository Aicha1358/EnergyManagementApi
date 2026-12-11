using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Model
{
    public class Outlet
    {
        public int OutletId { get; set; }
        public int RoomId { get; set; }
        public string OutletName { get; set; } = string.Empty;
        public OutletType OutletType { get; set; }
        public bool IsActive { get; set; } = true;

        public Room? Room { get; set; }
        public ICollection<OutletConnection> OutletConnections { get; set; } = new List<OutletConnection>();
    }
}
