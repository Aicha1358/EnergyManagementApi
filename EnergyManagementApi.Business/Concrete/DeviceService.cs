using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Mapping;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Devices;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class DeviceService : IDeviceService
    {
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<DeviceCategory> _categoryRepository;
        private readonly IGenericRepository<Outlet> _outletRepository;
        private readonly IGenericRepository<Room> _roomRepository;
        private readonly IGenericRepository<OutletConnection> _connectionRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IValidator<CreateDeviceRequest> _createValidator;
        private readonly IValidator<UpdateDeviceRequest> _updateValidator;
        private readonly IValidator<PlugDeviceRequest> _plugValidator;
        private readonly TimeProvider _timeProvider;

        public DeviceService(
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<DeviceCategory> categoryRepository,
            IGenericRepository<Outlet> outletRepository,
            IGenericRepository<Room> roomRepository,
            IGenericRepository<OutletConnection> connectionRepository,
            IHouseAccessService houseAccessService,
            IValidator<CreateDeviceRequest> createValidator,
            IValidator<UpdateDeviceRequest> updateValidator,
            IValidator<PlugDeviceRequest> plugValidator,
            TimeProvider timeProvider)
        {
            _deviceRepository = deviceRepository;
            _templateRepository = templateRepository;
            _categoryRepository = categoryRepository;
            _outletRepository = outletRepository;
            _roomRepository = roomRepository;
            _connectionRepository = connectionRepository;
            _houseAccessService = houseAccessService;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _plugValidator = plugValidator;
            _timeProvider = timeProvider;
        }

        public async Task<IReadOnlyList<DeviceDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var devices = await _deviceRepository.GetWhere(p => p.HouseId == houseId, p => p.Category, p => p.Template);
            return await ToDtosAsync(houseId, devices);
        }

        public async Task<DeviceDto> GetByIdAsync(int deviceId, CancellationToken cancellationToken = default)
        {
            var device = await FindDeviceAsync(deviceId);
            await _houseAccessService.GetViewableHouseAsync(device.HouseId, cancellationToken);
            return (await ToDtosAsync(device.HouseId, new[] { device }))[0];
        }

        public async Task<DeviceDto> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default)
        {
            await _createValidator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(request.HouseId, cancellationToken);

            DeviceTemplate? template = null;
            if (request.TemplateId.HasValue)
            {
                template = await _templateRepository.GetFirstOrDefaultAsync(p => p.TemplateId == request.TemplateId.Value)
                    ?? throw new BusinessRuleException("The selected appliance template does not exist.");
            }

            var categoryId = template?.CategoryId ?? request.CategoryId!.Value;
            if (template is null && !await _categoryRepository.AnyAsync(p => p.CategoryId == categoryId, cancellationToken))
            {
                throw new BusinessRuleException("The selected category does not exist.");
            }

            // Template values are copied on purpose so each appliance can be customised (see report, Database section).
            var device = new Device
            {
                HouseId = request.HouseId,
                CategoryId = categoryId,
                TemplateId = template?.TemplateId,
                DeviceName = request.DeviceName.Trim(),
                Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim(),
                EnergyClass = string.IsNullOrWhiteSpace(request.EnergyClass) ? null : request.EnergyClass.Trim().ToUpperInvariant(),
                RatedPowerW = request.RatedPowerW ?? template!.RatedPowerW,
                StandbyPowerW = request.StandbyPowerW ?? template?.StandbyPowerW ?? 0m,
                AvgDailyHours = request.AvgDailyHours ?? template?.AvgDailyHours ?? 0m,
                IsShiftable = request.IsShiftable ?? template?.IsShiftable ?? false,
                IsPortable = request.IsPortable ?? template?.IsPortable ?? false,
                IsActive = true,
                CreatedAt = Now()
            };
            await _deviceRepository.InsertAsync(device, cancellationToken);

            if (request.OutletId.HasValue)
            {
                await PlugInternalAsync(device, request.OutletId.Value, cancellationToken);
            }

            return await GetByIdAsync(device.DeviceId, cancellationToken);
        }

        public async Task<DeviceDto> UpdateAsync(int deviceId, UpdateDeviceRequest request, CancellationToken cancellationToken = default)
        {
            await _updateValidator.EnsureValidAsync(request, cancellationToken);
            var device = await GetEditableDeviceAsync(deviceId, cancellationToken);

            device.ApplyFrom(request);
            await _deviceRepository.UpdateAsync(device, cancellationToken);
            return await GetByIdAsync(deviceId, cancellationToken);
        }

        public async Task DeleteAsync(int deviceId, CancellationToken cancellationToken = default)
        {
            var device = await GetEditableDeviceAsync(deviceId, cancellationToken);
            await _deviceRepository.DeleteRangeAsync(new[] { device }, cancellationToken);
        }

        public async Task<DeviceDto> PlugAsync(int deviceId, PlugDeviceRequest request, CancellationToken cancellationToken = default)
        {
            await _plugValidator.EnsureValidAsync(request, cancellationToken);
            var device = await GetEditableDeviceAsync(deviceId, cancellationToken);
            await PlugInternalAsync(device, request.OutletId, cancellationToken);
            return await GetByIdAsync(deviceId, cancellationToken);
        }

        public async Task<DeviceDto> UnplugAsync(int deviceId, CancellationToken cancellationToken = default)
        {
            var device = await GetEditableDeviceAsync(deviceId, cancellationToken);
            var openConnections = (await _connectionRepository.GetWhere(p => p.DeviceId == device.DeviceId && p.UnpluggedAt == null)).ToList();
            if (openConnections.Count == 0)
            {
                throw new BusinessRuleException("This appliance is not plugged in.");
            }

            var now = Now();
            openConnections.ForEach(c => c.UnpluggedAt = now);
            await _connectionRepository.SaveChangesAsync(cancellationToken);
            return await GetByIdAsync(deviceId, cancellationToken);
        }

        /// <summary>
        /// Records that the appliance is plugged into the outlet. Rules:
        /// the outlet must be in the same house and active; a fixed-appliance or free outlet holds one appliance,
        /// a lighting circuit may hold several; plugging into a new outlet closes the previous connection (moving it).
        /// </summary>
        private async Task PlugInternalAsync(Device device, int outletId, CancellationToken cancellationToken)
        {
            var outlet = await _outletRepository.GetFirstOrDefaultAsync(p => p.OutletId == outletId, p => p.Room);
            if (outlet?.Room is null || outlet.Room.HouseId != device.HouseId)
            {
                throw new BusinessRuleException("The outlet does not belong to this appliance's house.");
            }
            if (!outlet.IsActive)
            {
                throw new BusinessRuleException("The outlet is not active.");
            }
            if (!device.IsActive)
            {
                throw new BusinessRuleException("The appliance is not active.");
            }

            var openOnOutlet = (await _connectionRepository.GetWhere(p => p.OutletId == outletId && p.UnpluggedAt == null, p => p.Device)).ToList();
            if (openOnOutlet.Any(c => c.DeviceId == device.DeviceId))
            {
                return;
            }
            if (outlet.OutletType != OutletType.LightingCircuit && openOnOutlet.Count > 0)
            {
                var occupant = openOnOutlet[0].Device?.DeviceName ?? "another appliance";
                throw new ConflictException($"The outlet is in use by {occupant}. Unplug it first.");
            }

            var now = Now();
            var previous = await _connectionRepository.GetWhere(p => p.DeviceId == device.DeviceId && p.UnpluggedAt == null);
            foreach (var connection in previous)
            {
                connection.UnpluggedAt = now;
            }

            // InsertAsync saves the closed previous connections and the new one together.
            await _connectionRepository.InsertAsync(new OutletConnection
            {
                OutletId = outletId,
                DeviceId = device.DeviceId,
                PluggedAt = now,
                Detection = DetectionMethod.Manual,
                IsConfirmed = true
            }, cancellationToken);
        }

        private async Task<Device> FindDeviceAsync(int deviceId)
            => await _deviceRepository.GetFirstOrDefaultAsync(p => p.DeviceId == deviceId, p => p.Category, p => p.Template)
               ?? throw new NotFoundException("Appliance not found.");

        private async Task<Device> GetEditableDeviceAsync(int deviceId, CancellationToken cancellationToken)
        {
            var device = await FindDeviceAsync(deviceId);
            await _houseAccessService.GetEditableHouseAsync(device.HouseId, cancellationToken);
            return device;
        }

        private async Task<IReadOnlyList<DeviceDto>> ToDtosAsync(int houseId, IEnumerable<Device> devices)
        {
            var deviceList = devices.OrderBy(d => d.DeviceId).ToList();
            var deviceIds = deviceList.Select(d => d.DeviceId).ToList();
            var connections = await _connectionRepository.GetWhere(p => deviceIds.Contains(p.DeviceId) && p.UnpluggedAt == null, p => p.Outlet);
            var roomNames = (await _roomRepository.GetWhere(p => p.HouseId == houseId)).ToDictionary(r => r.RoomId, r => r.RoomName);

            return deviceList.Select(d =>
            {
                var outlet = connections.Where(c => c.DeviceId == d.DeviceId).OrderByDescending(c => c.PluggedAt).FirstOrDefault()?.Outlet;
                var roomName = outlet is null ? null : roomNames.GetValueOrDefault(outlet.RoomId);
                return d.ToDto(outlet, roomName);
            }).ToList();
        }

        private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;
    }
}
