using FluentValidation;

namespace EnergyManagementApi.Business.Validation
{
    public static class CommonRules
    {
        public static IRuleBuilderOptions<T, string?> PhoneNumber<T>(this IRuleBuilder<T, string?> rule)
            => rule.MaximumLength(20).Matches(@"^[0-9+\s()-]*$").WithMessage("Phone may contain only digits, spaces and + ( ) -.");
    }
}
