using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class HouseAccessService : IHouseAccessService
    {
        private readonly IGenericRepository<House> _houseRepository;
        private readonly ICurrentUserService _currentUserService;

        public HouseAccessService(IGenericRepository<House> houseRepository, ICurrentUserService currentUserService)
        {
            _houseRepository = houseRepository;
            _currentUserService = currentUserService;
        }

        public async Task<House> GetViewableHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            var house = await FindAsync(houseId);
            if (house.UserId == _currentUserService.UserId || _currentUserService.HasPermission(PermissionKeys.HousesViewAll))
            {
                return house;
            }
            throw HouseNotFound();
        }

        public async Task<House> GetEditableHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            var house = await FindAsync(houseId);
            if (house.UserId == _currentUserService.UserId && _currentUserService.HasPermission(PermissionKeys.HousesManage))
            {
                return house;
            }
            if (_currentUserService.HasPermission(PermissionKeys.HousesViewAll))
            {
                throw new ForbiddenException("Houses can be viewed for support but not changed.");
            }
            throw HouseNotFound();
        }

        private async Task<House> FindAsync(int houseId)
            => await _houseRepository.GetFirstOrDefaultAsync(p => p.HouseId == houseId, p => p.Tariff, p => p.User)
               ?? throw HouseNotFound();

        private static NotFoundException HouseNotFound() => new("House not found.");
    }
}
