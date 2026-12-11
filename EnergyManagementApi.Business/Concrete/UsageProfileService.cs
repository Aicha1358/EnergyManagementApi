using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class UsageProfileService : IUsageProfileService
    {
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Tariff> _tariffRepository;

        public UsageProfileService(
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Tariff> tariffRepository)
        {
            _readingRepository = readingRepository;
            _deviceRepository = deviceRepository;
            _tariffRepository = tariffRepository;
        }

        public async Task<HouseUsageProfile> BuildAsync(ConsumptionSource source, int days, CancellationToken cancellationToken = default)
        {
            var from = source.AsOf.AddDays(-(days - 1));
            if (from < source.Simulation.StartDate)
            {
                from = source.Simulation.StartDate;
            }
            var houseId = source.House.HouseId;
            var hourly = await _readingRepository.GetHourlyConsumerTotalsAsync(source.Simulation.SimulationId, from, source.AsOf, cancellationToken);
            var devices = (await _deviceRepository.GetWhere(p => p.HouseId == houseId, p => p.Category)).ToDictionary(d => d.DeviceId);

            var appliances = hourly
                .Where(h => h.DeviceId.HasValue && devices.ContainsKey(h.DeviceId.Value))
                .GroupBy(h => h.DeviceId!.Value)
                .Select(g =>
                {
                    var total = new decimal[24];
                    var standby = new decimal[24];
                    foreach (var row in g)
                    {
                        total[row.Hour] += row.TotalKwh;
                        standby[row.Hour] += row.StandbyKwh;
                    }
                    var mainOutlet = g.GroupBy(r => r.OutletId).OrderByDescending(o => o.Sum(r => r.TotalKwh)).First().Key;
                    return new ApplianceUsage { Device = devices[g.Key], OutletId = mainOutlet, TotalKwhByHour = total, StandbyKwhByHour = standby };
                })
                .OrderBy(a => a.Device.DeviceId)
                .ToList();

            var houseByHour = new decimal[24];
            foreach (var row in hourly)
            {
                houseByHour[row.Hour] += row.TotalKwh;
            }

            var tariffs = (await _tariffRepository.GetWhere(p => true, p => p.TariffRates))
                .OrderBy(t => t.TariffId)
                .Select(t => new TariffPrices(t, TariffPricing.BuildHourlyPrices(t.TariffRates)))
                .ToList();

            return new HouseUsageProfile
            {
                House = source.House,
                WindowDays = source.AsOf.DayNumber - from.DayNumber + 1,
                Appliances = appliances,
                HouseKwhByHour = houseByHour,
                CurrentTariff = tariffs.First(t => t.Tariff.TariffId == source.House.TariffId),
                AllTariffs = tariffs
            };
        }
    }
}
