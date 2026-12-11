using EnergyManagementApi.Common.Dto.Rooms;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Rooms
{
    public class UpdateRoomRequestValidator : AbstractValidator<UpdateRoomRequest>
    {
        public UpdateRoomRequestValidator()
        {
            RuleFor(p => p.RoomName).NotEmpty().MaximumLength(60);
            RuleFor(p => p.RoomType).IsInEnum();
            RuleFor(p => p.FloorNo).LessThanOrEqualTo((byte)50);
            FloorPlanRules.AddBoxRules(this, p => p.PosX, p => p.PosY, p => p.Width, p => p.Height);
        }
    }
}
