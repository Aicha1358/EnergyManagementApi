using EnergyManagementApi.Common.Dto.Auth;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Auth
{
    public class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(p => p.Email).NotEmpty().EmailAddress();
            RuleFor(p => p.Password).NotEmpty();
        }
    }
}
