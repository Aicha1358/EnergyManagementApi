using EnergyManagementApi.Common.Dto.Users;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Users
{
    public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
    {
        public CreateUserRequestValidator()
        {
            RuleFor(p => p.FullName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.Email).NotEmpty().EmailAddress().MaximumLength(150);
            RuleFor(p => p.Phone).PhoneNumber();
            RuleFor(p => p.Password).StrongPassword();
            RuleFor(p => p.RoleId).GreaterThan(0);
        }
    }

    public class UpdateUserRoleRequestValidator : AbstractValidator<UpdateUserRoleRequest>
    {
        public UpdateUserRoleRequestValidator()
        {
            RuleFor(p => p.RoleId).GreaterThan(0);
        }
    }
}
