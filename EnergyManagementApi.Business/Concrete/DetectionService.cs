using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Detection;
using EnergyManagementApi.Common.Dto.Devices;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class DetectionService : IDetectionService
    {
        public const int DetectionDays = 30;
        public const int MaxCandidates = 3;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IDeviceService _deviceService;
        private readonly IEnergyReadingRepository _readingRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<OutletConnection> _connectionRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IValidator<ConfirmDetectionRequest> _validator;

        public DetectionService(
            IConsumptionSourceService sourceService,
            IHouseAccessService houseAccessService,
            IDeviceService deviceService,
            IEnergyReadingRepository readingRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<OutletConnection> connectionRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<Device> deviceRepository,
            IValidator<ConfirmDetectionRequest> validator)
        {
            _sourceService = sourceService;
            _houseAccessService = houseAccessService;
            _deviceService = deviceService;
            _readingRepository = readingRepository;
            _outletRepository = outletRepository;
            _connectionRepository = connectionRepository;
            _templateRepository = templateRepository;
            _deviceRepository = deviceRepository;
            _validator = validator;
        }

        public async Task<DetectionDto> GetByHouseAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var from = source.AsOf.AddDays(-(DetectionDays - 1));
            if (from < source.Simulation.StartDate)
            {
                from = source.Simulation.StartDate;
            }
            var loads = await _readingRepository.GetUnidentifiedLoadsAsync(source.Simulation.SimulationId, from, source.AsOf, cancellationToken);
            var templates = (await _templateRepository.GetWhere(p => true, p => p.Category)).ToList();
            var outlets = (await _outletRepository.GetWhere(p => p.Room!.HouseId == houseId, p => p.Room)).ToDictionary(o => o.OutletId);
            var occupants = (await _connectionRepository.GetWhere(p => p.UnpluggedAt == null && p.Outlet!.Room!.HouseId == houseId, p => p.Device))
                .GroupBy(c => c.OutletId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(c => c.Device!.DeviceName)));

            return new DetectionDto
            {
                HouseId = houseId,
                SimulationId = source.Simulation.SimulationId,
                From = from,
                To = source.AsOf,
                Outlets = loads
                    .Where(l => outlets.ContainsKey(l.OutletId))
                    .GroupBy(l => l.OutletId)
                    .OrderBy(g => g.Key)
                    .Select(g => new OutletDetectionDto
                    {
                        OutletId = g.Key,
                        OutletName = outlets[g.Key].OutletName,
                        RoomName = outlets[g.Key].Room?.RoomName,
                        CurrentDeviceName = occupants.GetValueOrDefault(g.Key),
                        Loads = GroupLoads(g, templates)
                    })
                    .ToList()
            };
        }

        public async Task<DeviceDto> ConfirmAsync(int houseId, ConsumptionQuery query, ConfirmDetectionRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var outlet = (await GetByHouseAsync(houseId, query, cancellationToken)).Outlets.FirstOrDefault(o => o.OutletId == request.OutletId)
                         ?? throw new BusinessRuleException("No unknown load was measured on this outlet, so there is nothing to confirm.");

            DeviceDto device;
            int typicalPowerW;
            if (request.TemplateId.HasValue)
            {
                var template = await _templateRepository.GetFirstOrDefaultAsync(p => p.TemplateId == request.TemplateId.Value)
                               ?? throw new BusinessRuleException("The selected catalogue model does not exist.");
                typicalPowerW = template.RatedPowerW;
                device = await _deviceService.CreateAsync(new CreateDeviceRequest
                {
                    HouseId = houseId,
                    TemplateId = template.TemplateId,
                    DeviceName = string.IsNullOrWhiteSpace(request.DeviceName) ? template.TemplateName : request.DeviceName.Trim(),
                    EnergyClass = request.EnergyClass,
                    OutletId = request.OutletId
                }, cancellationToken);
            }
            else
            {
                var existing = await _deviceRepository.GetFirstOrDefaultAsync(p => p.DeviceId == request.DeviceId!.Value && p.HouseId == houseId)
                               ?? throw new BusinessRuleException("The appliance does not belong to this house.");
                typicalPowerW = existing.RatedPowerW;
                device = await _deviceService.PlugAsync(existing.DeviceId, new PlugDeviceRequest { OutletId = request.OutletId }, cancellationToken);
            }

            // The connection just opened was recorded as manual: mark it as found by its power signature.
            var connection = await _connectionRepository.GetFirstOrDefaultAsync(p => p.DeviceId == device.DeviceId && p.OutletId == request.OutletId && p.UnpluggedAt == null);
            if (connection is not null)
            {
                var measured = outlet.Loads.OrderBy(l => Math.Abs(l.AvgPowerW - typicalPowerW)).First().AvgPowerW;
                connection.Detection = DetectionMethod.PowerSignature;
                connection.Confidence = typicalPowerW > 0 ? Math.Round(Math.Max(0, 1 - Math.Abs(measured - typicalPowerW) / typicalPowerW), 3) : null;
                connection.IsConfirmed = true;
                await _connectionRepository.UpdateAsync(connection, cancellationToken);
            }
            return device;
        }

        private static IReadOnlyList<DetectedLoadDto> GroupLoads(IEnumerable<UnidentifiedLoadDay> days, IReadOnlyCollection<DeviceTemplate> templates)
            => days
                .GroupBy(d => PowerSignatureMatcher.Match(d.RunningPowerW, templates).FirstOrDefault()?.Template.TemplateId)
                .Select(g =>
                {
                    var avg = Math.Round(g.Average(d => d.RunningPowerW), 0);
                    var candidates = PowerSignatureMatcher.Match(avg, templates).Take(MaxCandidates).Select(m => new DetectionCandidateDto
                    {
                        TemplateId = m.Template.TemplateId,
                        TemplateName = m.Template.TemplateName,
                        CategoryName = m.Template.Category?.CategoryName,
                        TypicalPowerW = m.Template.RatedPowerW,
                        MinPowerW = m.Template.MinPowerW,
                        MaxPowerW = m.Template.MaxPowerW,
                        Score = m.Score
                    }).ToList();
                    return new DetectedLoadDto
                    {
                        AvgPowerW = avg,
                        MinPowerW = g.Min(d => d.RunningPowerW),
                        MaxPowerW = g.Max(d => d.RunningPowerW),
                        Days = g.Count(),
                        TotalKwh = Math.Round(g.Sum(d => d.TotalKwh), 3),
                        FirstSeen = g.Min(d => d.Date),
                        LastSeen = g.Max(d => d.Date),
                        IsUnidentified = g.Key is null,
                        Candidates = candidates
                    };
                })
                .OrderByDescending(l => l.TotalKwh)
                .ToList();
    }
}
