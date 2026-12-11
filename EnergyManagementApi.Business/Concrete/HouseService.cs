using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Houses;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class HouseService : IHouseService
    {
        private readonly IGenericRepository<House> _houseRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Tariff> _tariffRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IValidator<SaveHouseRequest> _validator;
        private readonly TimeProvider _timeProvider;

        public HouseService(
            IGenericRepository<House> houseRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Tariff> tariffRepository,
            IHouseAccessService houseAccessService,
            ICurrentUserService currentUserService,
            IValidator<SaveHouseRequest> validator,
            TimeProvider timeProvider)
        {
            _houseRepository = houseRepository;
            _roomRepository = roomRepository;
            _deviceRepository = deviceRepository;
            _tariffRepository = tariffRepository;
            _houseAccessService = houseAccessService;
            _currentUserService = currentUserService;
            _validator = validator;
            _timeProvider = timeProvider;
        }

        public async Task<IReadOnlyList<HouseDto>> GetMyHousesAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUserService.UserId;
            var houses = await _houseRepository.GetWhere(p => p.UserId == userId, p => p.Tariff, p => p.User);
            return await ToDtosWithCountsAsync(houses);
        }

        public async Task<IReadOnlyList<HouseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var houses = await _houseRepository.GetWhere(p => true, p => p.Tariff, p => p.User);
            return await ToDtosWithCountsAsync(houses);
        }

        public async Task<HouseDto> GetByIdAsync(int houseId, CancellationToken cancellationToken = default)
        {
            var house = await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            return (await ToDtosWithCountsAsync(new[] { house }))[0];
        }

        public async Task<HouseDto> CreateAsync(SaveHouseRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            await EnsureTariffExistsAsync(request.TariffId, cancellationToken);

            var house = new House
            {
                UserId = _currentUserService.UserId,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            house.ApplyFrom(request);
            await _houseRepository.InsertAsync(house, cancellationToken);

            return await GetByIdAsync(house.HouseId, cancellationToken);
        }

        public async Task<HouseDto> UpdateAsync(int houseId, SaveHouseRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            var house = await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            await EnsureTariffExistsAsync(request.TariffId, cancellationToken);

            house.ApplyFrom(request);
            await _houseRepository.UpdateAsync(house, cancellationToken);

            return await GetByIdAsync(houseId, cancellationToken);
        }

        public async Task DeleteAsync(int houseId, CancellationToken cancellationToken = default)
        {
            var house = await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            await _houseRepository.DeleteRangeAsync(new[] { house }, cancellationToken);
        }

        private async Task EnsureTariffExistsAsync(int tariffId, CancellationToken cancellationToken)
        {
            if (!await _tariffRepository.AnyAsync(p => p.TariffId == tariffId, cancellationToken))
            {
                throw new BusinessRuleException("The selected tariff does not exist.");
            }
        }

        private async Task<IReadOnlyList<HouseDto>> ToDtosWithCountsAsync(IEnumerable<House> houses)
        {
            var houseList = houses.OrderBy(h => h.HouseId).ToList();
            var ids = houseList.Select(h => h.HouseId).ToList();
            var rooms = await _roomRepository.GetWhere(p => ids.Contains(p.HouseId));
            var devices = await _deviceRepository.GetWhere(p => ids.Contains(p.HouseId));

            return houseList.Select(h => h.ToDto(
                rooms.Count(r => r.HouseId == h.HouseId),
                devices.Count(d => d.HouseId == h.HouseId))).ToList();
        }
    }
}
