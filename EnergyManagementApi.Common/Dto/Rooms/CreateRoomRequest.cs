namespace EnergyManagementApi.Common.Dto.Rooms
{
    public class CreateRoomRequest : UpdateRoomRequest
    {
        public int HouseId { get; set; }
    }
}
