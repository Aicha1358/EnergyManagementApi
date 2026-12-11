using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;

namespace EnergyManagementApi.Business.Helpers
{
    /// <summary>
    /// Rooms, outlets and appliances of a house (inactive ones included, because old readings point at them),
    /// used to turn per-outlet totals into room and appliance figures.
    /// </summary>
    public class HouseLayout
    {
        public const string UnidentifiedName = "Unidentified loads";

        public IReadOnlyDictionary<int, Room> Rooms { get; }
        public IReadOnlyDictionary<int, Outlet> Outlets { get; }
        public IReadOnlyDictionary<int, Device> Devices { get; }

        public HouseLayout(IEnumerable<Room> rooms, IEnumerable<Outlet> outlets, IEnumerable<Device> devices)
        {
            Rooms = rooms.ToDictionary(r => r.RoomId);
            Outlets = outlets.ToDictionary(o => o.OutletId);
            Devices = devices.ToDictionary(d => d.DeviceId);
        }

        public int? RoomOf(int outletId) => Outlets.TryGetValue(outletId, out var outlet) ? outlet.RoomId : null;

        /// <summary>
        /// One row per appliance (summed over outlets) plus one row for all unidentified loads, largest first.
        /// Previous totals, when given, add the change of average daily use.
        /// </summary>
        public IReadOnlyList<ApplianceConsumptionDto> ToAppliances(
            IEnumerable<ConsumerTotal> totals, int days, IEnumerable<ConsumerTotal>? previous = null, int previousDays = 0)
        {
            var current = totals.ToList();
            var grandTotal = current.Sum(t => t.TotalKwh);
            var previousByDevice = previous?.GroupBy(t => t.DeviceId).ToDictionary(g => g.Key ?? 0, g => g.Sum(t => t.TotalKwh));

            return current
                .GroupBy(t => t.DeviceId)
                .Select(g =>
                {
                    var kwh = g.Sum(t => t.TotalKwh);
                    var mainOutlet = g.OrderByDescending(t => t.TotalKwh).First().OutletId;
                    var roomId = g.Key.HasValue ? RoomOf(mainOutlet) : null;
                    Devices.TryGetValue(g.Key ?? 0, out var device);
                    decimal? previousKwh = previousByDevice is null ? null
                        : previousByDevice.TryGetValue(g.Key ?? 0, out var p) ? p : null;

                    return new ApplianceConsumptionDto
                    {
                        DeviceId = g.Key,
                        DeviceName = device?.DeviceName ?? UnidentifiedName,
                        CategoryName = device?.Category?.CategoryName,
                        RoomId = roomId,
                        RoomName = roomId.HasValue && Rooms.TryGetValue(roomId.Value, out var room) ? room.RoomName : null,
                        TotalKwh = ConsumptionMath.Kwh(kwh),
                        StandbyKwh = ConsumptionMath.Kwh(g.Sum(t => t.StandbyKwh)),
                        CostTl = ConsumptionMath.Tl(g.Sum(t => t.CostTl)),
                        SharePercent = ConsumptionMath.Percent(kwh, grandTotal),
                        ChangePercent = ConsumptionMath.DailyAverageChange(kwh, days, previousKwh, previousDays)
                    };
                })
                .OrderByDescending(a => a.TotalKwh)
                .ToList();
        }
    }

    public static class HouseLayoutLoader
    {
        public static async Task<HouseLayout> LoadAsync(
            int houseId,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Device> deviceRepository)
        {
            var rooms = await roomRepository.GetWhere(p => p.HouseId == houseId);
            var outlets = await outletRepository.GetWhere(p => p.Room!.HouseId == houseId);
            var devices = await deviceRepository.GetWhere(p => p.HouseId == houseId, p => p.Category);
            return new HouseLayout(rooms, outlets, devices);
        }
    }
}
