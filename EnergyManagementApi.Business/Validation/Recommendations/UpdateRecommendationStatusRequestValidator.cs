using EnergyManagementApi.Common.Dto.Recommendations;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Recommendations
{
    public class UpdateRecommendationStatusRequestValidator : AbstractValidator<UpdateRecommendationStatusRequest>
    {
        public UpdateRecommendationStatusRequestValidator()
        {
            RuleFor(p => p.Status).IsInEnum();
        }
    }
}
