using EnergyManagementApi.Common.Dto.WhatIf;
using EnergyManagementApi.Common.Enum;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.WhatIf
{
    public class WhatIfActionRequestValidator : AbstractValidator<WhatIfActionRequest>
    {
        public WhatIfActionRequestValidator()
        {
            RuleFor(p => p.ActionType).IsInEnum();
            When(p => p.ActionType != WhatIfActionType.ChangeTariff, () =>
                RuleFor(p => p.DeviceId).NotNull().WithMessage("Choose an appliance.").GreaterThan(0));
            When(p => p.ActionType == WhatIfActionType.ShiftToNight, () =>
                RuleFor(p => p.NewStartHour).InclusiveBetween((byte)0, (byte)23));
            When(p => p.ActionType == WhatIfActionType.ReduceUsage, () =>
                RuleFor(p => p.HoursReduced).NotNull().WithMessage("Enter how many hours less a day.")
                    .GreaterThan(0).LessThanOrEqualTo(24));
            When(p => p.ActionType == WhatIfActionType.ReplaceDevice, () =>
                RuleFor(p => p.NewTemplateId).GreaterThan(0));
            When(p => p.ActionType == WhatIfActionType.ChangeTariff, () =>
                RuleFor(p => p.NewTariffId).NotNull().WithMessage("Choose a tariff.").GreaterThan(0));
        }
    }

    public class CalculateWhatIfRequestValidator : AbstractValidator<CalculateWhatIfRequest>
    {
        public const int MaxActions = 20;

        public CalculateWhatIfRequestValidator()
        {
            RuleFor(p => p.Actions).NotEmpty().WithMessage("Add at least one change.")
                .Must(a => a.Count <= MaxActions).WithMessage($"A scenario can have at most {MaxActions} changes.");
            RuleForEach(p => p.Actions).SetValidator(new WhatIfActionRequestValidator());
        }
    }

    public class SaveWhatIfRequestValidator : AbstractValidator<SaveWhatIfRequest>
    {
        public SaveWhatIfRequestValidator()
        {
            Include(new CalculateWhatIfRequestValidator());
            RuleFor(p => p.ScenarioName).NotEmpty().MaximumLength(100);
        }
    }
}
