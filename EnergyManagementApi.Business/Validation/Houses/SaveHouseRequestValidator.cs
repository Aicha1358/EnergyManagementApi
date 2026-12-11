using EnergyManagementApi.Common.Dto.Houses;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Houses
{
    public class SaveHouseRequestValidator : AbstractValidator<SaveHouseRequest>
    {
        public SaveHouseRequestValidator()
        {
            RuleFor(p => p.HouseName).NotEmpty().MaximumLength(100);
            RuleFor(p => p.City).NotEmpty().MaximumLength(60);
            RuleFor(p => p.Address).MaximumLength(255);
            RuleFor(p => p.AreaM2).GreaterThan(0).LessThanOrEqualTo(10000);
            RuleFor(p => p.ResidentCount).InclusiveBetween((byte)1, (byte)50);
            RuleFor(p => p.HouseType).IsInEnum();
            RuleFor(p => p.HeatingType).IsInEnum();
            RuleFor(p => p.TariffId).GreaterThan(0);
        }
    }
}
