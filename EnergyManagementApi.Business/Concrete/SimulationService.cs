using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Simulation;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Simulations;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace EnergyManagementApi.Business.Concrete
{
    public class SimulationService : ISimulationService
    {
        private readonly IGenericRepository<Simulation> _simulationRepository;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<OutletConnection> _connectionRepository;
        private readonly IGenericRepository<TariffRate> _tariffRateRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly ICurrentUserService _currentUserService;
        private readonly ITemperatureProvider _temperatureProvider;
        private readonly IConsumptionSimulator _simulator;
        private readonly IScenarioProfileFactory _scenarioProfileFactory;
        private readonly IValidator<RunSimulationRequest> _validator;
        private readonly TimeProvider _timeProvider;
        private readonly IAlertService _alertService;
        private readonly ILogger<SimulationService> _logger;

        public SimulationService(
            IGenericRepository<Simulation> simulationRepository,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<OutletConnection> connectionRepository,
            IGenericRepository<TariffRate> tariffRateRepository,
            IHouseAccessService houseAccessService,
            ICurrentUserService currentUserService,
            ITemperatureProvider temperatureProvider,
            IConsumptionSimulator simulator,
            IScenarioProfileFactory scenarioProfileFactory,
            IValidator<RunSimulationRequest> validator,
            TimeProvider timeProvider,
            IAlertService alertService,
            ILogger<SimulationService> logger)
        {
            _simulationRepository = simulationRepository;
            _readingRepository = readingRepository;
            _deviceRepository = deviceRepository;
            _outletRepository = outletRepository;
            _connectionRepository = connectionRepository;
            _tariffRateRepository = tariffRateRepository;
            _houseAccessService = houseAccessService;
            _currentUserService = currentUserService;
            _temperatureProvider = temperatureProvider;
            _simulator = simulator;
            _scenarioProfileFactory = scenarioProfileFactory;
            _validator = validator;
            _timeProvider = timeProvider;
            _alertService = alertService;
            _logger = logger;
        }

        public async Task<SimulationDto> RunAsync(RunSimulationRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            var house = await _houseAccessService.GetEditableHouseAsync(request.HouseId, cancellationToken);

            var existing = await _simulationRepository.CountAsync(p => p.HouseId == house.HouseId, cancellationToken);
            if (existing >= SimulationLimits.MaxPerHouse)
            {
                throw new BusinessRuleException($"A house can keep at most {SimulationLimits.MaxPerHouse} simulations. Delete an older one first.");
            }

            // Appliances count where they are plugged in now; unplugged or inactive ones use no energy.
            var outlets = (await _outletRepository.GetWhere(p => p.Room!.HouseId == house.HouseId && p.IsActive)).ToList();
            var outletIds = outlets.Select(o => o.OutletId).ToHashSet();
            var devices = (await _deviceRepository.GetWhere(p => p.HouseId == house.HouseId && p.IsActive, p => p.Category, p => p.Template))
                .ToDictionary(d => d.DeviceId);
            var connections = (await _connectionRepository.GetWhere(p => p.UnpluggedAt == null && p.Device!.HouseId == house.HouseId))
                .Where(c => outletIds.Contains(c.OutletId) && devices.ContainsKey(c.DeviceId))
                .ToList();
            var placed = connections.Select(c => new PlacedDevice(devices[c.DeviceId], c.OutletId)).ToList();
            var emptyFreeOutlets = outlets
                .Where(o => o.OutletType == OutletType.Free && connections.All(c => c.OutletId != o.OutletId))
                .Select(o => o.OutletId)
                .ToList();

            if (placed.Count == 0 && !(request.IncludeUnidentifiedLoads && emptyFreeOutlets.Count > 0))
            {
                throw new BusinessRuleException("Plug at least one active appliance into an active outlet before running a simulation.");
            }

            var prices = TariffPricing.BuildHourlyPrices(await _tariffRateRepository.GetWhere(p => p.TariffId == house.TariffId));
            var temperatures = await _temperatureProvider.GetDailyTemperaturesAsync(house.City, request.StartDate, request.EndDate, cancellationToken);

            var simulation = new Simulation
            {
                HouseId = house.HouseId,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Scenario = request.Scenario,
                Status = SimulationStatus.Running,
                CreatedBy = _currentUserService.UserId,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            await _simulationRepository.InsertAsync(simulation, cancellationToken);

            try
            {
                var readings = _simulator.Simulate(new SimulationInput
                {
                    SimulationId = simulation.SimulationId,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    Scenario = _scenarioProfileFactory.Get(request.Scenario),
                    Devices = placed,
                    EmptyFreeOutletIds = emptyFreeOutlets,
                    IncludeUnidentifiedLoads = request.IncludeUnidentifiedLoads,
                    HourlyPrices = prices,
                    HouseHeating = house.HeatingType,
                    Temperatures = temperatures
                });
                await _readingRepository.BulkInsertAsync(readings, cancellationToken);

                simulation.Status = SimulationStatus.Completed;
                await _simulationRepository.UpdateAsync(simulation, cancellationToken);
                _logger.LogInformation("Simulation {SimulationId} for house {HouseId}: {Count} readings, temperatures {Sources}.",
                    simulation.SimulationId, house.HouseId, readings.Count,
                    string.Join(", ", temperatures.Values.GroupBy(t => t.Source).Select(g => $"{g.Key} {g.Count()} days")));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulation {SimulationId} failed.", simulation.SimulationId);
                await MarkFailedAsync(simulation.SimulationId);
                throw;
            }

            try
            {
                // New data may cross a goal or show unusual use: raise the alerts now, as a meter would.
                await _alertService.CheckHouseAsync(house.HouseId, new ConsumptionQuery { SimulationId = simulation.SimulationId }, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Alert check after simulation {SimulationId} failed.", simulation.SimulationId);
            }

            return await GetByIdAsync(simulation.SimulationId, cancellationToken);
        }

        public async Task<IReadOnlyList<SimulationDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var simulations = (await _simulationRepository.GetWhere(p => p.HouseId == houseId))
                .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.SimulationId).ToList();
            return await ToDtosAsync(simulations, cancellationToken);
        }

        public async Task<SimulationDto> GetByIdAsync(int simulationId, CancellationToken cancellationToken = default)
        {
            var simulation = await FindViewableAsync(simulationId, cancellationToken);
            return (await ToDtosAsync(new[] { simulation }, cancellationToken))[0];
        }

        public async Task<IReadOnlyList<DailyConsumptionDto>> GetDailyAsync(int simulationId, CancellationToken cancellationToken = default)
        {
            await FindViewableAsync(simulationId, cancellationToken);
            return (await _readingRepository.GetDailyTotalsAsync(simulationId, cancellationToken: cancellationToken))
                .Select(d => new DailyConsumptionDto { Date = d.Date, TotalKwh = Math.Round(d.TotalKwh, 3), TotalCostTl = Math.Round(d.TotalCostTl, 2) })
                .ToList();
        }

        public async Task DeleteAsync(int simulationId, CancellationToken cancellationToken = default)
        {
            var simulation = await _simulationRepository.GetFirstOrDefaultAsync(p => p.SimulationId == simulationId)
                             ?? throw new NotFoundException("Simulation not found.");
            await _houseAccessService.GetEditableHouseAsync(simulation.HouseId, cancellationToken);

            await _readingRepository.DeleteBySimulationAsync(simulationId, cancellationToken);
            await _simulationRepository.DeleteAsync(simulationId, cancellationToken);
        }

        private async Task<Simulation> FindViewableAsync(int simulationId, CancellationToken cancellationToken)
        {
            var simulation = await _simulationRepository.GetFirstOrDefaultAsync(p => p.SimulationId == simulationId)
                             ?? throw new NotFoundException("Simulation not found.");
            try
            {
                await _houseAccessService.GetViewableHouseAsync(simulation.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                // Do not reveal that another user's simulation exists.
                throw new NotFoundException("Simulation not found.");
            }
            return simulation;
        }

        private async Task MarkFailedAsync(int simulationId)
        {
            try
            {
                await _readingRepository.DeleteBySimulationAsync(simulationId);
                var simulation = await _simulationRepository.GetFirstOrDefaultAsync(p => p.SimulationId == simulationId);
                if (simulation is not null)
                {
                    simulation.Status = SimulationStatus.Failed;
                    await _simulationRepository.UpdateAsync(simulation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not mark simulation {SimulationId} as failed.", simulationId);
            }
        }

        private async Task<IReadOnlyList<SimulationDto>> ToDtosAsync(IReadOnlyList<Simulation> simulations, CancellationToken cancellationToken)
        {
            var totals = (await _readingRepository.GetSimulationTotalsAsync(simulations.Select(s => s.SimulationId).ToList(), cancellationToken))
                .ToDictionary(t => t.SimulationId);

            return simulations.Select(s =>
            {
                totals.TryGetValue(s.SimulationId, out var total);
                return new SimulationDto
                {
                    SimulationId = s.SimulationId,
                    HouseId = s.HouseId,
                    StartDate = s.StartDate,
                    EndDate = s.EndDate,
                    Scenario = s.Scenario,
                    Status = s.Status,
                    CreatedBy = s.CreatedBy,
                    CreatedAt = s.CreatedAt,
                    ReadingCount = total?.ReadingCount ?? 0,
                    TotalKwh = Math.Round(total?.TotalKwh ?? 0, 3),
                    TotalCostTl = Math.Round(total?.TotalCostTl ?? 0, 2)
                };
            }).ToList();
        }
    }
}
