using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Goals;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class GoalService : IGoalService
    {
        private readonly IGenericRepository<ConsumptionGoal> _goalRepository;
        private readonly IHouseAccessService _houseAccessService;
        private readonly IAlertService _alertService;
        private readonly IValidator<SaveGoalRequest> _validator;

        public GoalService(
            IGenericRepository<ConsumptionGoal> goalRepository,
            IHouseAccessService houseAccessService,
            IAlertService alertService,
            IValidator<SaveGoalRequest> validator)
        {
            _goalRepository = goalRepository;
            _houseAccessService = houseAccessService;
            _alertService = alertService;
            _validator = validator;
        }

        public async Task<IReadOnlyList<GoalDto>> GetByHouseAsync(int houseId, CancellationToken cancellationToken = default)
        {
            await _houseAccessService.GetViewableHouseAsync(houseId, cancellationToken);
            return (await _goalRepository.GetWhere(p => p.HouseId == houseId))
                .OrderByDescending(g => g.GoalMonth)
                .Select(ToDto)
                .ToList();
        }

        public async Task<GoalDto> SaveAsync(int houseId, SaveGoalRequest request, CancellationToken cancellationToken = default)
        {
            await _validator.EnsureValidAsync(request, cancellationToken);
            await _houseAccessService.GetEditableHouseAsync(houseId, cancellationToken);
            var month = new DateOnly(request.GoalMonth.Year, request.GoalMonth.Month, 1);

            var goal = await _goalRepository.GetFirstOrDefaultAsync(p => p.HouseId == houseId && p.GoalMonth == month);
            var isNew = goal is null;
            goal ??= new ConsumptionGoal { HouseId = houseId, GoalMonth = month };
            goal.TargetKwh = request.TargetKwh;
            goal.TargetCostTl = request.TargetCostTl;
            goal.AlertAt80 = request.AlertAt80;
            goal.AlertOnExceed = request.AlertOnExceed;
            goal.AlertUnidentified = request.AlertUnidentified;

            if (isNew)
            {
                await _goalRepository.InsertAsync(goal, cancellationToken);
            }
            else
            {
                await _goalRepository.UpdateAsync(goal, cancellationToken);
            }

            await _alertService.EvaluateGoalAsync(goal.GoalId, cancellationToken);
            return ToDto(goal);
        }

        public async Task DeleteAsync(int goalId, CancellationToken cancellationToken = default)
        {
            var goal = await _goalRepository.GetFirstOrDefaultAsync(p => p.GoalId == goalId)
                       ?? throw new NotFoundException("Goal not found.");
            try
            {
                await _houseAccessService.GetEditableHouseAsync(goal.HouseId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new NotFoundException("Goal not found.");
            }
            await _goalRepository.DeleteRangeAsync(new[] { goal }, cancellationToken);
        }

        private static GoalDto ToDto(ConsumptionGoal g) => new()
        {
            GoalId = g.GoalId,
            HouseId = g.HouseId,
            GoalMonth = g.GoalMonth,
            TargetKwh = g.TargetKwh,
            TargetCostTl = g.TargetCostTl,
            AlertAt80 = g.AlertAt80,
            AlertOnExceed = g.AlertOnExceed,
            AlertUnidentified = g.AlertUnidentified
        };
    }
}
