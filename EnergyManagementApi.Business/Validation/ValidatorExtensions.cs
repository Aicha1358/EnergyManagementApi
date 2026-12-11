using EnergyManagementApi.Common.Exceptions;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation
{
    public static class ValidatorExtensions
    {
        /// <summary>
        /// Validates the request and throws <see cref="ValidationFailedException"/> with all errors grouped by property.
        /// </summary>
        public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T instance, CancellationToken cancellationToken = default)
        {
            var result = await validator.ValidateAsync(instance, cancellationToken);
            if (result.IsValid)
            {
                return;
            }

            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
            throw new ValidationFailedException(errors);
        }

        public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule)
            => rule.NotEmpty()
                .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
                .Matches("[A-Za-z]").WithMessage("Password must contain at least one letter.")
                .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
    }
}
