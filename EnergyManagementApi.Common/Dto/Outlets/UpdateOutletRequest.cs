using EnergyManagementApi.Common.Enum;

namespace EnergyManagementApi.Common.Dto.Outlets
{
    public class UpdateOutletRequest
    {
        public string OutletName { get; set; } = string.Empty;
        public OutletType OutletType { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
