using EnergyManagementApi.Common.Dto.Goals;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Goals
{
    public class SaveGoalRequestValidator : AbstractValidator<SaveGoalRequest>
    {
        public SaveGoalRequestValidator()
        {
            RuleFor(p => p.GoalMonth).NotEmpty();
            RuleFor(p => p).Must(p => p.TargetKwh.HasValue || p.TargetCostTl.HasValue)
                .WithName("TargetKwh").WithMessage("Set a goal in kWh, in TL or both.");
            RuleFor(p => p.TargetKwh).GreaterThan(0).LessThanOrEqualTo(100000).When(p => p.TargetKwh.HasValue);
            RuleFor(p => p.TargetCostTl).GreaterThan(0).LessThanOrEqualTo(1000000).When(p => p.TargetCostTl.HasValue);
        }
    }
}
