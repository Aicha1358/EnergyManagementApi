using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Rooms
{
    /// <summary>Rooms are stored as percentages of the plan, so every box must stay inside 0-100.</summary>
    public static class FloorPlanRules
    {
        public const decimal MinRoomSize = 2m;

        public static void AddBoxRules<T>(AbstractValidator<T> validator,
            Func<T, decimal> posX, Func<T, decimal> posY, Func<T, decimal> width, Func<T, decimal> height)
        {
            validator.RuleFor(p => posX(p)).InclusiveBetween(0m, 100m).OverridePropertyName("PosX");
            validator.RuleFor(p => posY(p)).InclusiveBetween(0m, 100m).OverridePropertyName("PosY");
            validator.RuleFor(p => width(p)).InclusiveBetween(MinRoomSize, 100m).OverridePropertyName("Width");
            validator.RuleFor(p => height(p)).InclusiveBetween(MinRoomSize, 100m).OverridePropertyName("Height");
            validator.RuleFor(p => p).Must(p => posX(p) + width(p) <= 100m)
                .OverridePropertyName("Width").WithMessage("The room must fit inside the plan horizontally (PosX + Width <= 100).");
            validator.RuleFor(p => p).Must(p => posY(p) + height(p) <= 100m)
                .OverridePropertyName("Height").WithMessage("The room must fit inside the plan vertically (PosY + Height <= 100).");
        }
    }
}
