namespace EnergyManagementApi.Common.Dto.Outlets
{
    public class CreateOutletRequest : UpdateOutletRequest
    {
        public int RoomId { get; set; }
    }
}
