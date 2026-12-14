using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Simulations;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Simulations
{
    public class RunSimulationRequestValidator : AbstractValidator<RunSimulationRequest>
    {
        public RunSimulationRequestValidator(TimeProvider timeProvider)
        {
            // Read "today" on each validation, so a long-running API keeps the right window.
            DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetLocalNow().Date);
            const int days = SimulationLimits.DaysAroundToday;

            RuleFor(p => p.HouseId).GreaterThan(0);
            RuleFor(p => p.Scenario).IsInEnum();
            RuleFor(p => p.StartDate).NotEmpty()
                .Must(d => d >= Today().AddDays(-days))
                .WithMessage($"The start date can be at most {days} days before today.");
            RuleFor(p => p.EndDate).NotEmpty()
                .GreaterThanOrEqualTo(p => p.StartDate).WithMessage("End date must be on or after the start date.")
                .Must(d => d <= Today().AddDays(days))
                .WithMessage($"The end date can be at most {days} days after today.");
        }
    }
}
