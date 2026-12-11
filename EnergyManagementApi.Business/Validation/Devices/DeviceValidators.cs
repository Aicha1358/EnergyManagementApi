using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Devices;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Devices
{
    public static class DeviceRules
    {
        public const int MaxPowerW = 20000;

        public static IRuleBuilderOptions<T, string?> ValidEnergyClass<T>(this IRuleBuilder<T, string?> rule)
            => rule.Must(value => string.IsNullOrWhiteSpace(value) || EnergyClasses.All.Contains(value.Trim().ToUpperInvariant()))
                .WithMessage("Energy class must be one of: " + string.Join(", ", EnergyClasses.All) + ".");
    }

    public class UpdateDeviceRequestValidator : AbstractValidator<UpdateDeviceRequest>
    {
        public UpdateDeviceRequestValidator()
        {
            RuleFor(p => p.DeviceName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.Brand).MaximumLength(60);
            RuleFor(p => p.EnergyClass).ValidEnergyClass();
            RuleFor(p => p.RatedPowerW).InclusiveBetween(1, DeviceRules.MaxPowerW);
            RuleFor(p => p.StandbyPowerW).InclusiveBetween(0m, 500m);
            RuleFor(p => p.AvgDailyHours).InclusiveBetween(0m, 24m);
        }
    }

    public class CreateDeviceRequestValidator : AbstractValidator<CreateDeviceRequest>
    {
        public CreateDeviceRequestValidator()
        {
            RuleFor(p => p.HouseId).GreaterThan(0);
            RuleFor(p => p.DeviceName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.Brand).MaximumLength(60);
            RuleFor(p => p.EnergyClass).ValidEnergyClass();
            RuleFor(p => p).Must(p => p.TemplateId.HasValue || p.CategoryId.HasValue)
                .OverridePropertyName("TemplateId").WithMessage("Choose a template from the catalogue or a category.");
            RuleFor(p => p.RatedPowerW).NotNull().When(p => !p.TemplateId.HasValue)
                .WithMessage("Rated power is required when no template is chosen.");
            RuleFor(p => p.RatedPowerW).InclusiveBetween(1, DeviceRules.MaxPowerW).When(p => p.RatedPowerW.HasValue);
            RuleFor(p => p.StandbyPowerW).InclusiveBetween(0m, 500m).When(p => p.StandbyPowerW.HasValue);
            RuleFor(p => p.AvgDailyHours).InclusiveBetween(0m, 24m).When(p => p.AvgDailyHours.HasValue);
        }
    }

    public class PlugDeviceRequestValidator : AbstractValidator<PlugDeviceRequest>
    {
        public PlugDeviceRequestValidator()
        {
            RuleFor(p => p.OutletId).GreaterThan(0);
        }
    }
}
