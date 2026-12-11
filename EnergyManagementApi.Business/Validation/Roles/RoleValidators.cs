using EnergyManagementApi.Common.Dto.Roles;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Roles
{
    public class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
    {
        public CreateRoleRequestValidator()
        {
            RuleFor(p => p.RoleName).NotEmpty().MaximumLength(50).Matches(@"^[A-Za-z][A-Za-z0-9 _-]*$")
                .WithMessage("Role name must start with a letter and contain only letters, digits, spaces, _ or -.");
            RuleFor(p => p.PermissionKeys).NotNull();
        }
    }

    public class UpdateRolePermissionsRequestValidator : AbstractValidator<UpdateRolePermissionsRequest>
    {
        public UpdateRolePermissionsRequestValidator()
        {
            RuleFor(p => p.PermissionKeys).NotNull();
        }
    }
}
