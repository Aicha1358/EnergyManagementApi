using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Common.Dto.Tariffs;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class TariffService : ITariffService
    {
        private readonly IGenericRepository<Tariff> _tariffRepository;

        public TariffService(IGenericRepository<Tariff> tariffRepository)
        {
            _tariffRepository = tariffRepository;
        }

        public async Task<IReadOnlyList<TariffDto>> GetAllAsync(CancellationToken cancellationToken = default)
            => (await _tariffRepository.GetWhere(p => true, p => p.TariffRates)).OrderBy(t => t.TariffId).Select(t => t.ToDto()).ToList();
    }
}
