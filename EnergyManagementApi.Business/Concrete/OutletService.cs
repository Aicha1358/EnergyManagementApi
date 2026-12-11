using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Outlets;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class OutletService : IOutletService
    {
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<OutletConnection> _connectionRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IValidator<CreateOutletRequest> _createValidator;
        private readonly IValidator<UpdateOutletRequest> _updateValidator;

        public OutletService(
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<OutletConnection> connectionRepository,
            IHouseAccessService houseAccessService,
            IValidator<CreateOutletRequest> createValidator,
            IValidator<UpdateOutletRequest> updateValidator)
        {
            _outletRepository = outletRepository;
            _roomRepository = roomRepository;
            _connectionRepository = connectionRepository;
            _houseAccessService = houseAccessService;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        public async Task<IReadOnlyList<OutletDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var rooms = await _roomRepository.GetWhere(p => p.HouseId == houseId);
            var roomIds = rooms.Select(r => r.RoomId).ToList();
            var outlets = await _outletRepository.GetWhere(p => roomIds.Contains(p.RoomId));
            return await ToDtosAsync(outlets, rooms);
        }

        public async Task<IReadOnlyList<OutletDto>> GetByRoomAsync(int roomId, CancellationToken cancellationToken = default)
        {
            var room = await _roomRepository.GetFirstOrDefaultAsync(p => p.RoomId == roomId)
                ?? throw new NotFoundException("Room not found.");
            await _houseAccessService.GetViewableHouseAsync(room.HouseId, cancellationToken);
            var outlets = await _outletRepository.GetWhere(p => p.RoomId == roomId);
            return await ToDtosAsync(outlets, new[] { room });
        }

        public async Task<OutletDto> CreateAsync(CreateOutletRequest request, CancellationToken cancellationToken = default)
        {
            await _createValidator.EnsureValidAsync(request, cancellationToken);
            var room = await _roomRepository.GetFirstOrDefaultAsync(p => p.RoomId == request.RoomId)
                ?? throw new NotFoundException("Room not found.");
            await _houseAccessService.GetEditableHouseAsync(room.HouseId, cancellationToken);

            var outlet = new Outlet { RoomId = room.RoomId };
            outlet.ApplyFrom(request);
            await _outletRepository.InsertAsync(outlet, cancellationToken);
            return outlet.ToDto(room.RoomName, Array.Empty<OutletConnection>());
        }

        public async Task<OutletDto> UpdateAsync(int outletId, UpdateOutletRequest request, CancellationToken cancellationToken = default)
        {
            await _updateValidator.EnsureValidAsync(request, cancellationToken);
            var outlet = await GetEditableOutletAsync(outletId, cancellationToken);

            var openConnections = await GetOpenConnectionsAsync(new[] { outletId });
            if (request.OutletType != OutletType.LightingCircuit && openConnections.Count > 1)
            {
                throw new BusinessRuleException("Only a lighting circuit can have several appliances. Unplug the extra appliances first.");
            }

            outlet.ApplyFrom(request);
            await _outletRepository.UpdateAsync(outlet, cancellationToken);
            return outlet.ToDto(outlet.Room!.RoomName, openConnections);
        }

        public async Task DeleteAsync(int outletId, CancellationToken cancellationToken = default)
        {
            var outlet = await GetEditableOutletAsync(outletId, cancellationToken);
            await _outletRepository.DeleteRangeAsync(new[] { outlet }, cancellationToken);
        }

        private async Task<Outlet> GetEditableOutletAsync(int outletId, CancellationToken cancellationToken)
        {
            var outlet = await _outletRepository.GetFirstOrDefaultAsync(p => p.OutletId == outletId, p => p.Room)
                ?? throw new NotFoundException("Outlet not found.");
            await _houseAccessService.GetEditableHouseAsync(outlet.Room!.HouseId, cancellationToken);
            return outlet;
        }

        private async Task<List<OutletConnection>> GetOpenConnectionsAsync(IReadOnlyCollection<int> outletIds)
            => (await _connectionRepository.GetWhere(p => outletIds.Contains(p.OutletId) && p.UnpluggedAt == null, p => p.Device)).ToList();

        private async Task<IReadOnlyList<OutletDto>> ToDtosAsync(IEnumerable<Outlet> outlets, IEnumerable<Room> rooms)
        {
            var outletList = outlets.OrderBy(o => o.RoomId).ThenBy(o => o.OutletId).ToList();
            var roomNames = rooms.ToDictionary(r => r.RoomId, r => r.RoomName);
            var connections = await GetOpenConnectionsAsync(outletList.Select(o => o.OutletId).ToList());

            return outletList.Select(o => o.ToDto(
                roomNames.GetValueOrDefault(o.RoomId, string.Empty),
                connections.Where(c => c.OutletId == o.OutletId).OrderBy(c => c.PluggedAt))).ToList();
        }
    }
}
