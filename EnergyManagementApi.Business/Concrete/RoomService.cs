using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Rooms;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class RoomService : IRoomService
    {
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IValidator<CreateRoomRequest> _createValidator;
        private readonly IValidator<UpdateRoomRequest> _updateValidator;
        private readonly IValidator<UpdateRoomLayoutRequest> _layoutValidator;

        public RoomService(
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IHouseAccessService houseAccessService,
            IValidator<CreateRoomRequest> createValidator,
            IValidator<UpdateRoomRequest> updateValidator,
            IValidator<UpdateRoomLayoutRequest> layoutValidator)
        {
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _houseAccessService = houseAccessService;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _layoutValidator = layoutValidator;
        }

        public async Task<IReadOnlyList<RoomDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var rooms = await _roomRepository.GetWhere(p => p.HouseId == houseId);
            return await ToDtosAsync(rooms);
        }

        public async Task<RoomDto> CreateAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
        {
            await _createValidator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(request.HouseId, cancellationToken);

            var room = new Room { HouseId = request.HouseId };
            room.ApplyFrom(request);
            await _roomRepository.InsertAsync(room, cancellationToken);
            return room.ToDto();
        }

        public async Task<RoomDto> UpdateAsync(int roomId, UpdateRoomRequest request, CancellationToken cancellationToken = default)
        {
            await _updateValidator.EnsureValidAsync(request, cancellationToken);
            var room = await GetEditableRoomAsync(roomId, cancellationToken);

            room.ApplyFrom(request);
            await _roomRepository.UpdateAsync(room, cancellationToken);
            return (await ToDtosAsync(new[] { room }))[0];
        }

        public async Task<IReadOnlyList<RoomDto>> UpdateLayoutAsync(UpdateRoomLayoutRequest request, CancellationToken cancellationToken = default)
        {
            await _layoutValidator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(request.HouseId, cancellationToken);

            var rooms = (await _roomRepository.GetWhere(p => p.HouseId == request.HouseId)).ToDictionary(r => r.RoomId);
            var unknown = request.Rooms.Where(item => !rooms.ContainsKey(item.RoomId)).Select(item => item.RoomId).ToList();
            if (unknown.Count > 0)
            {
                throw new BusinessRuleException($"Rooms {string.Join(", ", unknown)} do not belong to this house.");
            }

            foreach (var item in request.Rooms)
            {
                var room = rooms[item.RoomId];
                room.PosX = item.PosX;
                room.PosY = item.PosY;
                room.Width = item.Width;
                room.Height = item.Height;
            }

            // The rooms were loaded (tracked) above, so one SaveChanges writes every new position in a single transaction.
            await _roomRepository.SaveChangesAsync(cancellationToken);
            return await ToDtosAsync(rooms.Values);
        }

        public async Task DeleteAsync(int roomId, CancellationToken cancellationToken = default)
        {
            var room = await GetEditableRoomAsync(roomId, cancellationToken);
            await _roomRepository.DeleteRangeAsync(new[] { room }, cancellationToken);
        }

        private async Task<Room> GetEditableRoomAsync(int roomId, CancellationToken cancellationToken)
        {
            var room = await _roomRepository.GetFirstOrDefaultAsync(p => p.RoomId == roomId)
                ?? throw new NotFoundException("Room not found.");
            await _houseAccessService.GetEditableHouseAsync(room.HouseId, cancellationToken);
            return room;
        }

        private async Task<IReadOnlyList<RoomDto>> ToDtosAsync(IEnumerable<Room> rooms)
        {
            var roomList = rooms.OrderBy(r => r.FloorNo).ThenBy(r => r.RoomId).ToList();
            var ids = roomList.Select(r => r.RoomId).ToList();
            var outlets = await _outletRepository.GetWhere(p => ids.Contains(p.RoomId));
            return roomList.Select(r => r.ToDto(outlets.Count(o => o.RoomId == r.RoomId))).ToList();
        }
    }
}
