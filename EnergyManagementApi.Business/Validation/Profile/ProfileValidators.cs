using EnergyManagementApi.Common.Dto.Profile;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Profile
{
    public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
    {
        public UpdateProfileRequestValidator()
        {
            RuleFor(p => p.FullName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.Phone).PhoneNumber();
        }
    }

    public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
    {
        public ChangePasswordRequestValidator()
        {
            RuleFor(p => p.CurrentPassword).NotEmpty();
            RuleFor(p => p.NewPassword).StrongPassword()
                .NotEqual(p => p.CurrentPassword).WithMessage("The new password must differ from the current one.");
        }
    }
}
