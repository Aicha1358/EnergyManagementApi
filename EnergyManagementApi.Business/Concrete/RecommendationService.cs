using EnergyManagementApi.Business.Analysis;
using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Recommendations;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Consumption;
using EnergyManagementApi.Common.Dto.Recommendations;
using EnergyManagementApi.Common.Enum;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class RecommendationService : IRecommendationService
    {
        public const int AnalysisDays = 30;

        private readonly IConsumptionSourceService _sourceService;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IGenericRepository<Recommendation> _recommendationRepository;
        private readonly IUsageProfileService _usageProfileService;
        private readonly IEnumerable<IRecommendationRule> _rules;
        private readonly IValidator<UpdateRecommendationStatusRequest> _statusValidator;
        private readonly TimeProvider _timeProvider;

        public RecommendationService(
            IConsumptionSourceService sourceService,
            IHouseAccessService houseAccessService,
            IGenericRepository<Recommendation> recommendationRepository,
            IUsageProfileService usageProfileService,
            IEnumerable<IRecommendationRule> rules,
            IValidator<UpdateRecommendationStatusRequest> statusValidator,
            TimeProvider timeProvider)
        {
            _sourceService = sourceService;
            _houseAccessService = houseAccessService;
            _recommendationRepository = recommendationRepository;
            _usageProfileService = usageProfileService;
            _rules = rules;
            _statusValidator = statusValidator;
            _timeProvider = timeProvider;
        }

        public async Task<RecommendationListDto> GenerateAsync(int houseId, ConsumptionQuery query, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var source = await _sourceService.ResolveAsync(houseId, query, cancellationToken);
            var context = await _usageProfileService.BuildAsync(source, AnalysisDays, cancellationToken);
            var candidates = _rules.SelectMany(rule => rule.Evaluate(context)).ToList();

            var existing = (await _recommendationRepository.GetWhere(p => p.HouseId == houseId)).ToList();
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var added = new List<Recommendation>();

            foreach (var candidate in candidates)
            {
                var match = existing.FirstOrDefault(r => r.RecType == candidate.Type && r.DeviceId == candidate.DeviceId);
                if (match is null)
                {
                    added.Add(new Recommendation
                    {
                        HouseId = houseId,
                        DeviceId = candidate.DeviceId,
                        OutletId = candidate.OutletId,
                        RecType = candidate.Type,
                        Message = candidate.Message,
                        EstSavingKwh = Math.Round(candidate.SavingKwh, 2),
                        EstSavingTl = Math.Round(candidate.SavingTl, 2),
                        Status = RecommendationStatus.Pending,
                        CreatedAt = now
                    });
                }
                else if (match.Status == RecommendationStatus.Pending)
                {
                    // Same advice, fresher figures. Applied or rejected advice is the user's decision: left as is.
                    match.OutletId = candidate.OutletId;
                    match.Message = candidate.Message;
                    match.EstSavingKwh = Math.Round(candidate.SavingKwh, 2);
                    match.EstSavingTl = Math.Round(candidate.SavingTl, 2);
                    match.CreatedAt = now;
                }
            }

            var stale = existing
                .Where(r => r.Status == RecommendationStatus.Pending
                            && !candidates.Any(c => c.Type == r.RecType && c.DeviceId == r.DeviceId))
                .ToList();
            if (stale.Count > 0)
            {
                await _recommendationRepository.DeleteRangeAsync(stale, cancellationToken);
            }
            if (added.Count > 0)
            {
                await _recommendationRepository.AddRangeAsync(added, cancellationToken);
            }
            await _recommendationRepository.SaveChangesAsync(cancellationToken);

            return await ListAsync(houseId, null);
        }

        public async Task<RecommendationListDto> GetByHouseAsync(int houseId, RecommendationStatus? status, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            return await ListAsync(houseId, status);
        }

        public async Task<RecommendationDto> SetStatusAsync(int recommendationId, UpdateRecommendationStatusRequest request, CancellationToken cancellationToken = default)
        {
            await _statusValidator.EnsureValidAsync(request, cancellationToken);
            var recommendation = await _recommendationRepository.GetFirstOrDefaultAsync(p => p.RecommendationId == recommendationId, p => p.Device)
                                 ?? throw new NotFoundException("Recommendation not found.");
            try
            {
                await _houseAccessService.GetEditableHouseAsync(recommendation.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new NotFoundException("Recommendation not found.");
            }

            recommendation.Status = request.Status;
            await _recommendationRepository.UpdateAsync(recommendation, cancellationToken);
            return ToDto(recommendation);
        }

        private async Task<RecommendationListDto> ListAsync(int houseId, RecommendationStatus? status)
        {
            var all = (await _recommendationRepository.GetWhere(p => p.HouseId == houseId, p => p.Device)).ToList();
            var pending = all.Where(r => r.Status == RecommendationStatus.Pending).ToList();
            var applied = all.Where(r => r.Status == RecommendationStatus.Applied).ToList();

            return new RecommendationListDto
            {
                HouseId = houseId,
                PendingSavingKwh = pending.Sum(r => r.EstSavingKwh),
                PendingSavingTl = pending.Sum(r => r.EstSavingTl),
                AppliedSavingKwh = applied.Sum(r => r.EstSavingKwh),
                AppliedSavingTl = applied.Sum(r => r.EstSavingTl),
                Items = all
                    .Where(r => status is null || r.Status == status)
                    .OrderBy(r => r.Status)
                    .ThenByDescending(r => r.EstSavingTl)
                    .Select(ToDto)
                    .ToList()
            };
        }

        private static RecommendationDto ToDto(Recommendation r) => new()
        {
            RecommendationId = r.RecommendationId,
            HouseId = r.HouseId,
            DeviceId = r.DeviceId,
            DeviceName = r.Device?.DeviceName,
            OutletId = r.OutletId,
            RecType = r.RecType,
            Message = r.Message,
            EstSavingKwh = r.EstSavingKwh,
            EstSavingTl = r.EstSavingTl,
            Status = r.Status,
            CreatedAt = r.CreatedAt
        };
    }
}
