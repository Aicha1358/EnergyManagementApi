using EnergyManagementApi.Common.Dto.Users;

namespace EnergyManagementApi.Business.Interfaces
{
    public interface IUserService
    {
        Task<IReadOnlyList<UserDto>> GetAllAsync(UserFilter filter, CancellationToken cancellationToken = default);
        Task<UserDto> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
        Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
        Task<UserDto> SetStatusAsync(int userId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default);
        Task<UserDto> SetRoleAsync(int userId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default);
    }
}
