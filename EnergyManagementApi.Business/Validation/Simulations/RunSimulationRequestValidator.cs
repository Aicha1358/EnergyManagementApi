using EnergyManagementApi.Common.Dto.Simulations;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Simulations
{
    public class RunSimulationRequestValidator : AbstractValidator<RunSimulationRequest>
    {
        public const int MaxDays = 366;

        public RunSimulationRequestValidator()
        {
            RuleFor(p => p.HouseId).GreaterThan(0);
            RuleFor(p => p.Scenario).IsInEnum();
            RuleFor(p => p.StartDate).NotEmpty();
            RuleFor(p => p.EndDate).NotEmpty()
                .GreaterThanOrEqualTo(p => p.StartDate).WithMessage("End date must be on or after the start date.");
            RuleFor(p => p)
                .Must(p => p.EndDate.DayNumber - p.StartDate.DayNumber + 1 <= MaxDays)
                .WithName("EndDate")
                .WithMessage($"A simulation can cover at most {MaxDays} days.");
        }
    }
}
