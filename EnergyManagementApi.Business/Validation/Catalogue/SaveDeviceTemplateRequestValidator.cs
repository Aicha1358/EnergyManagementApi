using EnergyManagementApi.Business.Validation.Devices;
using EnergyManagementApi.Common.Dto.Catalogue;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Catalogue
{
    public class SaveDeviceTemplateRequestValidator : AbstractValidator<SaveDeviceTemplateRequest>
    {
        public SaveDeviceTemplateRequestValidator()
        {
            RuleFor(p => p.CategoryId).GreaterThan(0);
            RuleFor(p => p.TemplateName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.MinPowerW).GreaterThan(0);
            RuleFor(p => p.MaxPowerW).LessThanOrEqualTo(DeviceRules.MaxPowerW);
            RuleFor(p => p.RatedPowerW)
                .GreaterThanOrEqualTo(p => p.MinPowerW).WithMessage("Rated power must be within the min-max range.")
                .LessThanOrEqualTo(p => p.MaxPowerW).WithMessage("Rated power must be within the min-max range.");
            RuleFor(p => p.StandbyPowerW).InclusiveBetween(0m, 500m);
            RuleFor(p => p.AvgDailyHours).InclusiveBetween(0m, 24m);
        }
    }
}
