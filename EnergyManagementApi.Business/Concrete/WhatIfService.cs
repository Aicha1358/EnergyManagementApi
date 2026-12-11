using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.WhatIf;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class WhatIfService : IWhatIfService
    {
        /// <summary>The baseline month is the use of the 30 days up to AsOf.</summary>
        public const int AnalysisDays = 30;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IUsageProfileService _usageProfileService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IGenericRepository<WhatIfScenario> _scenarioRepository;
        private readonly IGenericRepository<Device> _deviceRepository;
        private readonly IGenericRepository<DeviceTemplate> _templateRepository;
        private readonly IGenericRepository<Tariff> _tariffRepository;
        private readonly IValidator<CalculateWhatIfRequest> _calculateValidator;
        private readonly IValidator<SaveWhatIfRequest> _saveValidator;
        private readonly TimeProvider _timeProvider;

        public WhatIfService(
            IConsumptionSourceService sourceService,
            IHouseAccessService houseAccessService,
            IUsageProfileService usageProfileService,
            ICurrentUserService currentUserService,
            IGenericRepository<WhatIfScenario> scenarioRepository,
            IGenericRepository<Device> deviceRepository,
            IGenericRepository<DeviceTemplate> templateRepository,
            IGenericRepository<Tariff> tariffRepository,
            IValidator<CalculateWhatIfRequest> calculateValidator,
            IValidator<SaveWhatIfRequest> saveValidator,
            TimeProvider timeProvider)
        {
            _sourceService = sourceService;
            _houseAccessService = houseAccessService;
            _usageProfileService = usageProfileService;
            _currentUserService = currentUserService;
            _scenarioRepository = scenarioRepository;
            _deviceRepository = deviceRepository;
            _templateRepository = templateRepository;
            _tariffRepository = tariffRepository;
            _calculateValidator = calculateValidator;
            _saveValidator = saveValidator;
            _timeProvider = timeProvider;
        }

        public async Task<WhatIfResultDto> CalculateAsync(int houseId, ConsumptionQuery query, CalculateWhatIfRequest request, CancellationToken cancellationToken = default)
        {
            await _calculateValidator.EnsureValidAsync(request, cancellationToken);
            var (source, outcome) = await RunAsync(houseId, query, request, cancellationToken);
            return ToDto(outcome, houseId, source.Simulation.SimulationId, includeHours: true);
        }

        public async Task<WhatIfResultDto> SaveAsync(int houseId, ConsumptionQuery query, SaveWhatIfRequest request, CancellationToken cancellationToken = default)
        {
            await _saveValidator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var (source, outcome) = await RunAsync(houseId, query, request, cancellationToken);

            var scenario = new WhatIfScenario
            {
                HouseId = houseId,
                BaseSimulationId = source.Simulation.SimulationId,
                UserId = _currentUserService.UserId,
                ScenarioName = request.ScenarioName.Trim(),
                BaselineKwh = Math.Round(outcome.BaselineKwh, 2),
                BaselineCostTl = Math.Round(outcome.BaselineCostTl, 2),
                ResultKwh = Math.Round(outcome.ResultKwh, 2),
                ResultCostTl = Math.Round(outcome.ResultCostTl, 2),
                IsSaved = true,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
                WhatIfActions = outcome.Steps.Select(s => new WhatIfAction
                {
                    ActionType = s.Action.Type,
                    DeviceId = s.Action.Appliance?.Device.DeviceId,
                    NewStartHour = s.Action.Type == WhatIfActionType.ShiftToNight ? s.Action.NewStartHour : null,
                    HoursReduced = s.Action.HoursReduced,
                    NewTemplateId = s.Action.NewTemplate?.TemplateId,
                    NewTariffId = s.Action.NewTariff?.Tariff.TariffId,
                    SavingKwh = Math.Round(s.SavingKwh, 2),
                    SavingTl = Math.Round(s.SavingTl, 2)
                }).ToList()
            };
            await _scenarioRepository.InsertAsync(scenario, cancellationToken);

            var result = ToDto(outcome, houseId, source.Simulation.SimulationId, includeHours: true);
            result.ScenarioId = scenario.ScenarioId;
            result.ScenarioName = scenario.ScenarioName;
            result.CreatedAt = scenario.CreatedAt;
            return result;
        }

        public async Task<IReadOnlyList<WhatIfResultDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            var scenarios = await _scenarioRepository.GetWhere(p => p.HouseId == houseId, p => p.WhatIfActions);
            var details = await LoadActionDetailsAsync(scenarios.SelectMany(s => s.WhatIfActions));
            return scenarios.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.ScenarioId)
                .Select(s => ToDto(s, details)).ToList();
        }

        public async Task<WhatIfResultDto> GetByIdAsync(int scenarioId, CancellationToken cancellationToken = default)
        {
            var scenario = await FindAsync(scenarioId, editable: false, cancellationToken);
            return ToDto(scenario, await LoadActionDetailsAsync(scenario.WhatIfActions));
        }

        public async Task DeleteAsync(int scenarioId, CancellationToken cancellationToken = default)
        {
            var scenario = await FindAsync(scenarioId, editable: true, cancellationToken);
            await _scenarioRepository.DeleteRangeAsync(new[] { scenario }, cancellationToken);
        }

        private async Task<(ConsumptionSource Source, WhatIfOutcome Outcome)> RunAsync(
            int houseId, ConsumptionQuery query, CalculateWhatIfRequest request, CancellationToken cancellationToken)
        {
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var profile = await _usageProfileService.BuildAsync(source, AnalysisDays, cancellationToken);
            var actions = await ResolveActionsAsync(houseId, profile, request.Actions);
            return (source, WhatIfCalculator.Calculate(profile, actions));
        }

        /// <summary>Checks every referenced appliance, template and tariff and loads them.</summary>
        private async Task<IReadOnlyList<ResolvedWhatIfAction>> ResolveActionsAsync(int houseId, HouseUsageProfile profile, IReadOnlyList<WhatIfActionRequest> requests)
        {
            var deviceIds = requests.Where(r => r.DeviceId.HasValue).Select(r => r.DeviceId!.Value).Distinct().ToList();
            var houseDevices = (await _deviceRepository.GetWhere(p => p.HouseId == houseId && deviceIds.Contains(p.DeviceId))).ToDictionary(d => d.DeviceId);
            var templateIds = requests.Where(r => r.NewTemplateId.HasValue).Select(r => r.NewTemplateId!.Value).Distinct().ToList();
            var templates = (await _templateRepository.GetWhere(p => templateIds.Contains(p.TemplateId))).ToDictionary(t => t.TemplateId);

            // "At night" without an hour means the night period of the tariff the scenario ends on.
            var finalTariffId = requests.LastOrDefault(r => r.ActionType == WhatIfActionType.ChangeTariff)?.NewTariffId ?? profile.CurrentTariff.Tariff.TariffId;
            var finalPrices = (profile.AllTariffs.FirstOrDefault(t => t.Tariff.TariffId == finalTariffId) ?? profile.CurrentTariff).HourlyPrices;
            var defaultNightStart = WhatIfCalculator.NightStartHour(finalPrices);

            var resolved = new List<ResolvedWhatIfAction>();
            foreach (var request in requests)
            {
                ApplianceUsage? appliance = null;
                if (request.ActionType != WhatIfActionType.ChangeTariff)
                {
                    var deviceId = request.DeviceId!.Value;
                    if (!houseDevices.TryGetValue(deviceId, out var device))
                    {
                        throw new BusinessRuleException($"Appliance {deviceId} does not belong to this house.");
                    }
                    appliance = profile.Appliances.FirstOrDefault(a => a.Device.DeviceId == deviceId)
                                ?? throw new BusinessRuleException($"{device.DeviceName} used no energy in the analysed period, so there is nothing to change.");
                }

                DeviceTemplate? template = null;
                if (request.ActionType == WhatIfActionType.ReplaceDevice && request.NewTemplateId.HasValue
                    && !templates.TryGetValue(request.NewTemplateId.Value, out template))
                {
                    throw new BusinessRuleException("The selected catalogue model does not exist.");
                }

                TariffPrices? tariff = null;
                if (request.ActionType == WhatIfActionType.ChangeTariff)
                {
                    tariff = profile.AllTariffs.FirstOrDefault(t => t.Tariff.TariffId == request.NewTariffId)
                             ?? throw new BusinessRuleException("The selected tariff does not exist.");
                }

                resolved.Add(new ResolvedWhatIfAction(request.ActionType, appliance,
                    request.ActionType == WhatIfActionType.ShiftToNight ? request.NewStartHour ?? defaultNightStart : null,
                    request.ActionType == WhatIfActionType.ReduceUsage ? request.HoursReduced : null, template, tariff));
            }
            return resolved;
        }

        private async Task<WhatIfScenario> FindAsync(int scenarioId, bool editable, CancellationToken cancellationToken)
        {
            var scenario = await _scenarioRepository.GetFirstOrDefaultAsync(p => p.ScenarioId == scenarioId, p => p.WhatIfActions)
                           ?? throw new NotFoundException("Scenario not found.");
            try
            {
                if (editable)
                {
                    await _houseAccessService.GetEditableHouseAsync(scenario.HouseId, cancellationToken);
                }
                else
                {
                    await _houseAccessService.GetViewableHouseAsync(scenario.HouseId, cancellationToken);
                }
            }
            catch (NotFoundException)
            {
                throw new NotFoundException("Scenario not found.");
            }
            return scenario;
        }

        private record ActionDetails(IReadOnlyDictionary<int, string> Devices, IReadOnlyDictionary<int, string> Templates, IReadOnlyDictionary<int, string> Tariffs);

        private async Task<ActionDetails> LoadActionDetailsAsync(IEnumerable<WhatIfAction> actions)
        {
            var list = actions.ToList();
            var deviceIds = list.Where(a => a.DeviceId.HasValue).Select(a => a.DeviceId!.Value).Distinct().ToList();
            var templateIds = list.Where(a => a.NewTemplateId.HasValue).Select(a => a.NewTemplateId!.Value).Distinct().ToList();
            var devices = (await _deviceRepository.GetWhere(p => deviceIds.Contains(p.DeviceId))).ToDictionary(d => d.DeviceId, d => d.DeviceName);
            var templates = (await _templateRepository.GetWhere(p => templateIds.Contains(p.TemplateId))).ToDictionary(t => t.TemplateId, t => t.TemplateName);
            var tariffIds = list.Where(a => a.NewTariffId.HasValue).Select(a => a.NewTariffId!.Value).Distinct().ToList();
            var tariffs = (await _tariffRepository.GetWhere(p => tariffIds.Contains(p.TariffId))).ToDictionary(t => t.TariffId, t => t.TariffName);
            return new ActionDetails(devices, templates, tariffs);
        }

        private static WhatIfResultDto ToDto(WhatIfOutcome outcome, int houseId, int simulationId, bool includeHours) => new()
        {
            HouseId = houseId,
            BaseSimulationId = simulationId,
            BaselineKwh = Math.Round(outcome.BaselineKwh, 2),
            BaselineCostTl = Math.Round(outcome.BaselineCostTl, 2),
            ResultKwh = Math.Round(outcome.ResultKwh, 2),
            ResultCostTl = Math.Round(outcome.ResultCostTl, 2),
            SavingKwh = Math.Round(outcome.BaselineKwh - outcome.ResultKwh, 2),
            SavingTl = Math.Round(outcome.BaselineCostTl - outcome.ResultCostTl, 2),
            SavingPercentTl = outcome.BaselineCostTl > 0 ? Math.Round((outcome.BaselineCostTl - outcome.ResultCostTl) * 100 / outcome.BaselineCostTl, 1) : 0,
            BaselineKwhByHour = includeHours ? outcome.BaselineKwhByHour.Select(k => Math.Round(k, 3)).ToList() : null,
            ResultKwhByHour = includeHours ? outcome.ResultKwhByHour.Select(k => Math.Round(k, 3)).ToList() : null,
            Actions = outcome.Steps.Select(s => new WhatIfActionResultDto
            {
                ActionType = s.Action.Type,
                DeviceId = s.Action.Appliance?.Device.DeviceId,
                DeviceName = s.Action.Appliance?.Device.DeviceName,
                NewStartHour = s.Action.Type == WhatIfActionType.ShiftToNight ? s.Action.NewStartHour : null,
                HoursReduced = s.Action.HoursReduced,
                NewTemplateId = s.Action.NewTemplate?.TemplateId,
                NewTemplateName = s.Action.NewTemplate?.TemplateName,
                NewTariffId = s.Action.NewTariff?.Tariff.TariffId,
                NewTariffName = s.Action.NewTariff?.Tariff.TariffName,
                SavingKwh = Math.Round(s.SavingKwh, 2),
                SavingTl = Math.Round(s.SavingTl, 2)
            }).ToList()
        };

        private static WhatIfResultDto ToDto(WhatIfScenario s, ActionDetails details) => new()
        {
            ScenarioId = s.ScenarioId,
            ScenarioName = s.ScenarioName,
            CreatedAt = s.CreatedAt,
            HouseId = s.HouseId,
            BaseSimulationId = s.BaseSimulationId,
            BaselineKwh = s.BaselineKwh,
            BaselineCostTl = s.BaselineCostTl,
            ResultKwh = s.ResultKwh,
            ResultCostTl = s.ResultCostTl,
            SavingKwh = s.BaselineKwh - s.ResultKwh,
            SavingTl = s.BaselineCostTl - s.ResultCostTl,
            SavingPercentTl = s.BaselineCostTl > 0 ? Math.Round((s.BaselineCostTl - s.ResultCostTl) * 100 / s.BaselineCostTl, 1) : 0,
            Actions = s.WhatIfActions.OrderBy(a => a.ActionId).Select(a => new WhatIfActionResultDto
            {
                ActionType = a.ActionType,
                DeviceId = a.DeviceId,
                DeviceName = a.DeviceId.HasValue && details.Devices.TryGetValue(a.DeviceId.Value, out var d) ? d : null,
                NewStartHour = a.NewStartHour,
                HoursReduced = a.HoursReduced,
                NewTemplateId = a.NewTemplateId,
                NewTemplateName = a.NewTemplateId.HasValue && details.Templates.TryGetValue(a.NewTemplateId.Value, out var t) ? t : null,
                NewTariffId = a.NewTariffId,
                NewTariffName = a.NewTariffId.HasValue && details.Tariffs.TryGetValue(a.NewTariffId.Value, out var tn) ? tn : null,
                SavingKwh = a.SavingKwh,
                SavingTl = a.SavingTl
            }).ToList()
        };
    }
}
