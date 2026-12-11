using EnergyManagementApi.Common.Dto.Rooms;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Rooms
{
    public class CreateRoomRequestValidator : AbstractValidator<CreateRoomRequest>
    {
        public CreateRoomRequestValidator()
        {
            Include(new UpdateRoomRequestValidator());
            RuleFor(p => p.HouseId).GreaterThan(0);
        }
    }
}
