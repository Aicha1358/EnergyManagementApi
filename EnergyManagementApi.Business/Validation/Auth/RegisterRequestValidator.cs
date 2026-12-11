using EnergyManagementApi.Common.Dto.Auth;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Auth
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            RuleFor(p => p.FullName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.Email).NotEmpty().EmailAddress().MaximumLength(150);
            RuleFor(p => p.Phone).PhoneNumber();
            RuleFor(p => p.Password).StrongPassword();
        }
    }
}
