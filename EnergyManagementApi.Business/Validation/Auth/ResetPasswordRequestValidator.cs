using EnergyManagementApi.Common.Dto.Auth;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Auth
{
    public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
    {
        public ResetPasswordRequestValidator()
        {
            RuleFor(p => p.Token).NotEmpty();
            RuleFor(p => p.NewPassword).StrongPassword();
        }
    }
}
