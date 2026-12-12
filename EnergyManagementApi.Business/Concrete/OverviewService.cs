using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Overview;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class OverviewService : IOverviewService
    {
        private const int RecentCount = 5;
        private const int TopCityCount = 5;

        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<Role> _roleRepository;
        private readonly IGenericRepository<House> _houseRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<Simulation> _simulationRepository;
        private readonly IGenericRepository<Recommendation> _recommendationRepository;
        private readonly IGenericRepository<WhatIfScenario> _scenarioRepository;
        private readonly IGenericRepository<Alert> _alertRepository;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly TimeProvider _timeProvider;

        public OverviewService(
            IGenericRepository<User> userRepository,
            IGenericRepository<Role> roleRepository,
            IGenericRepository<House> houseRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<Simulation> simulationRepository,
            IGenericRepository<Recommendation> recommendationRepository,
            IGenericRepository<WhatIfScenario> scenarioRepository,
            IGenericRepository<Alert> alertRepository,
            IEnergyReadingRepository readingRepository,
            TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _houseRepository = houseRepository;
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _deviceRepository = deviceRepository;
            _templateRepository = templateRepository;
            _simulationRepository = simulationRepository;
            _recommendationRepository = recommendationRepository;
            _scenarioRepository = scenarioRepository;
            _alertRepository = alertRepository;
            _readingRepository = readingRepository;
            _timeProvider = timeProvider;
        }

        public async Task<SystemOverviewDto> GetSystemOverviewAsync(CancellationToken cancellationToken = default)
        {
            var monthAgo = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-30);
            var users = (await _userRepository.GetAllAsync(cancellationToken)).ToList();
            var roles = (await _roleRepository.GetAllAsync(cancellationToken)).ToDictionary(r => r.RoleId, r => r.RoleName);
            var houses = (await _houseRepository.GetAllAsync(cancellationToken)).ToList();
            var simulations = (await _simulationRepository.GetAllAsync(cancellationToken)).ToList();
            var recommendations = (await _recommendationRepository.GetAllAsync(cancellationToken)).ToList();
            var readings = await _readingRepository.GetGrandTotalAsync(cancellationToken);
            var houseNames = houses.ToDictionary(h => h.HouseId, h => h.HouseName);

            return new SystemOverviewDto
            {
                UserCount = users.Count,
                ActiveUserCount = users.Count(u => u.IsActive),
                NewUsersLast30Days = users.Count(u => u.CreatedAt >= monthAgo),
                UsersByRole = users.GroupBy(u => roles.GetValueOrDefault(u.RoleId, "?"))
                    .Select(g => new NamedCountDto { Name = g.Key, Count = g.Count() })
                    .OrderByDescending(n => n.Count).ToList(),
                HouseCount = houses.Count,
                HousesByCity = houses.GroupBy(h => h.City.Trim())
                    .Select(g => new NamedCountDto { Name = g.Key, Count = g.Count() })
                    .OrderByDescending(n => n.Count).ThenBy(n => n.Name).Take(TopCityCount).ToList(),
                RoomCount = await _roomRepository.CountAsync(p => true, cancellationToken),
                OutletCount = await _outletRepository.CountAsync(p => p.IsActive, cancellationToken),
                ApplianceCount = await _deviceRepository.CountAsync(p => p.IsActive, cancellationToken),
                CatalogueModelCount = await _templateRepository.CountAsync(p => true, cancellationToken),
                SimulationCount = simulations.Count,
                CompletedSimulationCount = simulations.Count(s => s.Status == SimulationStatus.Completed),
                FailedSimulationCount = simulations.Count(s => s.Status == SimulationStatus.Failed),
                ReadingCount = readings.ReadingCount,
                SimulatedKwh = ConsumptionMath.Kwh(readings.TotalKwh),
                PendingRecommendationCount = recommendations.Count(r => r.Status == RecommendationStatus.Pending),
                AppliedRecommendationCount = recommendations.Count(r => r.Status == RecommendationStatus.Applied),
                AppliedSavingTl = ConsumptionMath.Tl(recommendations.Where(r => r.Status == RecommendationStatus.Applied).Sum(r => r.EstSavingTl)),
                SavedScenarioCount = await _scenarioRepository.CountAsync(p => p.IsSaved, cancellationToken),
                AlertCount = await _alertRepository.CountAsync(p => true, cancellationToken),
                UnreadAlertCount = await _alertRepository.CountAsync(p => !p.IsRead, cancellationToken),
                RecentUsers = users.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.UserId).Take(RecentCount)
                    .Select(u => new RecentUserDto
                    {
                        UserId = u.UserId,
                        FullName = u.FullName,
                        Email = u.Email,
                        RoleName = roles.GetValueOrDefault(u.RoleId, "?"),
                        IsActive = u.IsActive,
                        CreatedAt = u.CreatedAt,
                        LastLogin = u.LastLogin
                    }).ToList(),
                RecentSimulations = simulations.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.SimulationId).Take(RecentCount)
                    .Select(s => new RecentSimulationDto
                    {
                        SimulationId = s.SimulationId,
                        HouseId = s.HouseId,
                        HouseName = houseNames.GetValueOrDefault(s.HouseId, "?"),
                        StartDate = s.StartDate,
                        EndDate = s.EndDate,
                        Scenario = s.Scenario,
                        Status = s.Status,
                        CreatedAt = s.CreatedAt
                    }).ToList()
            };
        }

        public async Task<HomeStatsDto> GetHomeStatsAsync(CancellationToken cancellationToken = default)
        {
            var houses = (await _houseRepository.GetAllAsync(cancellationToken)).ToList();
            var readings = await _readingRepository.GetGrandTotalAsync(cancellationToken);
            var applied = await _recommendationRepository.GetWhere(p => p.Status == RecommendationStatus.Applied);
            return new HomeStatsDto
            {
                HouseCount = houses.Count,
                CityCount = houses.Select(h => h.City.Trim().ToLowerInvariant()).Distinct().Count(),
                ApplianceCount = await _deviceRepository.CountAsync(p => p.IsActive, cancellationToken),
                CatalogueModelCount = await _templateRepository.CountAsync(p => true, cancellationToken),
                SimulationCount = await _simulationRepository.CountAsync(p => p.Status == SimulationStatus.Completed, cancellationToken),
                SimulatedKwh = Math.Round(readings.TotalKwh, 0),
                RecommendationCount = await _recommendationRepository.CountAsync(p => true, cancellationToken),
                AppliedSavingTl = ConsumptionMath.Tl(applied.Sum(r => r.EstSavingTl))
            };
        }
    }
}
