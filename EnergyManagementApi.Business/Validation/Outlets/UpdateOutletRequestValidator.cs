using EnergyManagementApi.Common.Dto.Outlets;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Outlets
{
    public class UpdateOutletRequestValidator : AbstractValidator<UpdateOutletRequest>
    {
        public UpdateOutletRequestValidator()
        {
            RuleFor(p => p.OutletName).NotEmpty().MaximumLength(60);
            RuleFor(p => p.OutletType).IsInEnum();
        }
    }

    public class CreateOutletRequestValidator : AbstractValidator<CreateOutletRequest>
    {
        public CreateOutletRequestValidator()
        {
            Include(new UpdateOutletRequestValidator());
            RuleFor(p => p.RoomId).GreaterThan(0);
        }
    }
}
