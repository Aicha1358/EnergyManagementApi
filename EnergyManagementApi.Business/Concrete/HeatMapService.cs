using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.HeatMap;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Concrete
{
    public class HeatMapService : IHeatMapService
    {
        private readonly IConsumptionSourceService _sourceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<Recommendation> _recommendationRepository;
        private readonly IHouseAccessService _houseAccessService;

        public HeatMapService(
            IConsumptionSourceService sourceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<Recommendation> recommendationRepository,
            IHouseAccessService houseAccessService)
        {
            _sourceService = sourceService;
            _readingRepository = readingRepository;
            _roomRepository = roomRepository;
            _outletRepository = outletRepository;
            _deviceRepository = deviceRepository;
            _recommendationRepository = recommendationRepository;
            _houseAccessService = houseAccessService;
        }

        public async Task<HeatMapDto> GetAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var layout = await HouseLayoutLoader.LoadAsync(houseId, _roomRepository, _outletRepository, _deviceRepository);
            var (current, previous, previousDays) = await LoadMonthsAsync(source, cancellationToken);

            var byRoom = SumByRoom(layout, current);
            var previousByRoom = previous is null ? null : SumByRoom(layout, previous);
            var totalKwh = current.Sum(c => c.TotalKwh);
            var roomKwhTotal = byRoom.Values.Sum(v => v.Kwh);
            var maxRoomKwh = byRoom.Count == 0 ? 0 : byRoom.Values.Max(v => v.Kwh);

            var rooms = layout.Rooms.Values
                .OrderBy(r => r.FloorNo).ThenBy(r => r.RoomId)
                .Select(r =>
                {
                    byRoom.TryGetValue(r.RoomId, out var usage);
                    decimal? previousKwh = previousByRoom is null ? null
                        : previousByRoom.TryGetValue(r.RoomId, out var p) ? p.Kwh : 0;
                    return new HeatMapRoomDto
                    {
                        RoomId = r.RoomId,
                        RoomName = r.RoomName,
                        RoomType = r.RoomType,
                        FloorNo = r.FloorNo,
                        PosX = r.PosX,
                        PosY = r.PosY,
                        Width = r.Width,
                        Height = r.Height,
                        TotalKwh = ConsumptionMath.Kwh(usage.Kwh),
                        CostTl = ConsumptionMath.Tl(usage.Cost),
                        SharePercent = ConsumptionMath.Percent(usage.Kwh, totalKwh),
                        Intensity = maxRoomKwh <= 0 ? 0 : Math.Round(usage.Kwh / maxRoomKwh, 3),
                        ChangePercent = ConsumptionMath.DailyAverageChange(usage.Kwh, source.MonthDaysCovered, previousKwh, previousDays)
                    };
                })
                .ToList();

            return new HeatMapDto
            {
                HouseId = houseId,
                SimulationId = source.Simulation.SimulationId,
                MonthStart = source.MonthStart,
                AsOf = source.AsOf,
                HasPreviousMonth = previous is not null,
                TotalKwh = ConsumptionMath.Kwh(totalKwh),
                TotalCostTl = ConsumptionMath.Tl(current.Sum(c => c.CostTl)),
                UnassignedKwh = ConsumptionMath.Kwh(totalKwh - roomKwhTotal),
                Rooms = rooms
            };
        }

        public async Task<RoomConsumptionDto> GetRoomAsync(int roomId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var room = await _roomRepository.GetFirstOrDefaultAsync(p => p.RoomId == roomId)
                       ?? throw new NotFoundException("Room not found.");
            try
            {
                await _houseAccessService.GetViewableHouseAsync(room.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                // Do not reveal that another user's room exists.
                throw new NotFoundException("Room not found.");
            }
            var source = await _sourceService.ResolveAsync(room.HouseId, query, cancellationToken);

            var layout = await HouseLayoutLoader.LoadAsync(room.HouseId, _roomRepository, _outletRepository, _deviceRepository);
            var (current, previous, previousDays) = await LoadMonthsAsync(source, cancellationToken);
            bool InRoom(ConsumerTotal c) => layout.RoomOf(c.OutletId) == roomId;

            var roomCurrent = current.Where(InRoom).ToList();
            var roomPrevious = previous?.Where(InRoom).ToList();
            var totalKwh = roomCurrent.Sum(c => c.TotalKwh);
            decimal? previousKwh = roomPrevious?.Sum(c => c.TotalKwh);

            var outletIds = layout.Outlets.Values.Where(o => o.RoomId == roomId).Select(o => o.OutletId).ToList();
            var deviceIds = roomCurrent.Where(c => c.DeviceId.HasValue).Select(c => c.DeviceId!.Value).Distinct().ToList();
            var houseId = room.HouseId;
            var recommendations = await _recommendationRepository.GetWhere(p =>
                p.HouseId == houseId && p.Status == RecommendationStatus.Pending
                && ((p.OutletId != null && outletIds.Contains(p.OutletId.Value)) || (p.DeviceId != null && deviceIds.Contains(p.DeviceId.Value))));

            return new RoomConsumptionDto
            {
                RoomId = room.RoomId,
                RoomName = room.RoomName,
                SimulationId = source.Simulation.SimulationId,
                MonthStart = source.MonthStart,
                AsOf = source.AsOf,
                TotalKwh = ConsumptionMath.Kwh(totalKwh),
                CostTl = ConsumptionMath.Tl(roomCurrent.Sum(c => c.CostTl)),
                PreviousMonthKwh = previousKwh.HasValue ? ConsumptionMath.Kwh(previousKwh.Value) : null,
                ChangePercent = ConsumptionMath.DailyAverageChange(totalKwh, source.MonthDaysCovered, previousKwh, previousDays),
                Appliances = layout.ToAppliances(roomCurrent, source.MonthDaysCovered, roomPrevious, previousDays),
                Recommendations = recommendations
                    .OrderByDescending(r => r.EstSavingTl)
                    .Select(r => new RoomRecommendationDto
                    {
                        RecommendationId = r.RecommendationId,
                        DeviceId = r.DeviceId,
                        RecType = r.RecType,
                        Message = r.Message,
                        EstSavingKwh = r.EstSavingKwh,
                        EstSavingTl = r.EstSavingTl
                    })
                    .ToList()
            };
        }

        private async Task<(IReadOnlyList<ConsumerTotal> Current, IReadOnlyList<ConsumerTotal>? Previous, int PreviousDays)> LoadMonthsAsync(
            ConsumptionSource source, CancellationToken cancellationToken)
        {
            var simulationId = source.Simulation.SimulationId;
            var current = await _readingRepository.GetConsumerTotalsAsync(simulationId, source.MonthStart, source.AsOf, cancellationToken);
            if (source.PreviousMonth is not { } previousMonth)
            {
                return (current, null, 0);
            }
            var previous = await _readingRepository.GetConsumerTotalsAsync(simulationId, previousMonth.From, previousMonth.To, cancellationToken);
            return (current, previous, previousMonth.To.DayNumber - previousMonth.From.DayNumber + 1);
        }

        private static Dictionary<int, (decimal Kwh, decimal Cost)> SumByRoom(HouseLayout layout, IEnumerable<ConsumerTotal> totals)
            => totals
                .Select(t => (RoomId: layout.RoomOf(t.OutletId), t.TotalKwh, t.CostTl))
                .Where(t => t.RoomId.HasValue && t.TotalKwh > 0)
                .GroupBy(t => t.RoomId!.Value)
                .ToDictionary(g => g.Key, g => (g.Sum(t => t.TotalKwh), g.Sum(t => t.CostTl)));
    }
}
