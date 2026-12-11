namespace EnergyManagementApi.Common.Dto.Rooms
{
    /// <summary>Saves the positions of several rooms at once after dragging on the floor plan editor.</summary>
    public class UpdateRoomLayoutRequest
    {
        public int HouseId { get; set; }
        public List<RoomLayoutItem> Rooms { get; set; } = new();
    }
}
