using EnergyManagementApi.Common.Dto.Auth;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Auth
{
    public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
    {
        public ForgotPasswordRequestValidator()
        {
            RuleFor(p => p.Email).NotEmpty().EmailAddress();
        }
    }
}
