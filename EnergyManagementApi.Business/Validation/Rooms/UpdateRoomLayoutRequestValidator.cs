using EnergyManagementApi.Common.Dto.Rooms;
using FluentValidation;

namespace EnergyManagementApi.Business.Validation.Rooms
{
    public class UpdateRoomLayoutRequestValidator : AbstractValidator<UpdateRoomLayoutRequest>
    {
        public UpdateRoomLayoutRequestValidator()
        {
            RuleFor(p => p.HouseId).GreaterThan(0);
            RuleFor(p => p.Rooms).NotEmpty();
            RuleFor(p => p.Rooms).Must(rooms => rooms.Select(r => r.RoomId).Distinct().Count() == rooms.Count)
                .WithMessage("Each room may appear only once.");
            RuleForEach(p => p.Rooms).SetValidator(new RoomLayoutItemValidator());
        }
    }

    public class RoomLayoutItemValidator : AbstractValidator<RoomLayoutItem>
    {
        public RoomLayoutItemValidator()
        {
            RuleFor(p => p.RoomId).GreaterThan(0);
            FloorPlanRules.AddBoxRules(this, p => p.PosX, p => p.PosY, p => p.Width, p => p.Height);
        }
    }
}
