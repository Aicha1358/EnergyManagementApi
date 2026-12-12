using EnergyManagementApi.Common.Dto.Detection;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Detection
{
    public class ConfirmDetectionRequestValidator : AbstractValidator<ConfirmDetectionRequest>
    {
        public ConfirmDetectionRequestValidator()
        {
            RuleFor(p => p.OutletId).GreaterThan(0);
            RuleFor(p => p).Must(p => p.TemplateId.HasValue ^ p.DeviceId.HasValue)
                .WithName("TemplateId").WithMessage("Choose either a catalogue model or one of your appliances.");
            RuleFor(p => p.TemplateId).GreaterThan(0).When(p => p.TemplateId.HasValue);
            RuleFor(p => p.DeviceId).GreaterThan(0).When(p => p.DeviceId.HasValue);
            RuleFor(p => p.DeviceName).MaximumLength(100);
            RuleFor(p => p.EnergyClass).MaximumLength(5);
        }
    }
}
