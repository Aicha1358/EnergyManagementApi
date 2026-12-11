using EnergyManagementApi.Common.Dto.Rooms;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Mapping
{
    public static class RoomMappings
    {
        public static RoomDto ToDto(this Room room, int outletCount = 0) => new()
        {
            RoomId = room.RoomId,
            HouseId = room.HouseId,
            RoomName = room.RoomName,
            RoomType = room.RoomType,
            FloorNo = room.FloorNo,
            PosX = room.PosX,
            PosY = room.PosY,
            Width = room.Width,
            Height = room.Height,
            OutletCount = outletCount
        };

        public static void ApplyFrom(this Room room, UpdateRoomRequest request)
        {
            room.RoomName = request.RoomName.Trim();
            room.RoomType = request.RoomType;
            room.FloorNo = request.FloorNo;
            room.PosX = request.PosX;
            room.PosY = request.PosY;
            room.Width = request.Width;
            room.Height = request.Height;
        }
    }
}
