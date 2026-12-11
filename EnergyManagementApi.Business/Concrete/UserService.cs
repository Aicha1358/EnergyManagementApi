using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Users;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class UserService : IUserService
    {
        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<Role> _roleRepository;
        private readonly IGenericRepository<House> _houseRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ICurrentUserService _currentUserService;
        private readonly IAdminLockoutGuard _adminLockoutGuard;
        private readonly IValidator<CreateUserRequest> _createValidator;
        private readonly IValidator<UpdateUserRoleRequest> _roleValidator;
        private readonly TimeProvider _timeProvider;

        public UserService(
            IGenericRepository<User> userRepository,
            IGenericRepository<Role> roleRepository,
            IGenericRepository<House> houseRepository,
            IPasswordHasher passwordHasher,
            ICurrentUserService currentUserService,
            IAdminLockoutGuard adminLockoutGuard,
            IValidator<CreateUserRequest> createValidator,
            IValidator<UpdateUserRoleRequest> roleValidator,
            TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _houseRepository = houseRepository;
            _passwordHasher = passwordHasher;
            _currentUserService = currentUserService;
            _adminLockoutGuard = adminLockoutGuard;
            _createValidator = createValidator;
            _roleValidator = roleValidator;
            _timeProvider = timeProvider;
        }

        public async Task<IReadOnlyList<UserDto>> GetAllAsync(UserFilter filter, CancellationToken cancellationToken = default)
        {
            var search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();
            var users = await _userRepository.GetWhere(p =>
                    (search == null || p.FullName.Contains(search) || p.Email.Contains(search) || (p.Phone != null && p.Phone.Contains(search)))
                    && (filter.RoleId == null || p.RoleId == filter.RoleId)
                    && (filter.IsActive == null || p.IsActive == filter.IsActive),
                p => p.Role);
            return await ToDtosAsync(users);
        }

        public async Task<UserDto> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
            => (await ToDtosAsync(new[] { await FindUserAsync(userId) }))[0];

        public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
        {
            await _createValidator.EnsureValidAsync(request, cancellationToken);

            var email = EmailHelper.Normalize(request.Email);
            if (await _userRepository.AnyAsync(p => p.Email == email, cancellationToken))
            {
                throw new ConflictException("An account with this email already exists.");
            }
            await EnsureRoleExistsAsync(request.RoleId, cancellationToken);

            var user = new User
            {
                RoleId = request.RoleId,
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                PasswordHash = _passwordHasher.Hash(request.Password),
                IsActive = true,
                EmailNotifications = true,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            await _userRepository.InsertAsync(user, cancellationToken);
            return await GetByIdAsync(user.UserId, cancellationToken);
        }

        public async Task<UserDto> SetStatusAsync(int userId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default)
        {
            var user = await FindUserAsync(userId);
            if (user.IsActive == request.IsActive)
            {
                return await GetByIdAsync(userId, cancellationToken);
            }

            if (!request.IsActive)
            {
                if (user.UserId == _currentUserService.UserId)
                {
                    throw new BusinessRuleException("You cannot deactivate your own account.");
                }
                await _adminLockoutGuard.EnsureAnotherAdminRemainsAsync(user.UserId, null, cancellationToken);
            }

            user.IsActive = request.IsActive;
            await _userRepository.UpdateAsync(user, cancellationToken);
            return await GetByIdAsync(userId, cancellationToken);
        }

        public async Task<UserDto> SetRoleAsync(int userId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default)
        {
            await _roleValidator.EnsureValidAsync(request, cancellationToken);
            var user = await FindUserAsync(userId);
            if (user.RoleId == request.RoleId)
            {
                return await GetByIdAsync(userId, cancellationToken);
            }
            if (user.UserId == _currentUserService.UserId)
            {
                throw new BusinessRuleException("You cannot change your own role.");
            }
            await EnsureRoleExistsAsync(request.RoleId, cancellationToken);

            if (!await _adminLockoutGuard.RoleCanManageRolesAsync(request.RoleId, cancellationToken))
            {
                await _adminLockoutGuard.EnsureAnotherAdminRemainsAsync(user.UserId, null, cancellationToken);
            }

            user.RoleId = request.RoleId;
            await _userRepository.UpdateAsync(user, cancellationToken);
            return await GetByIdAsync(userId, cancellationToken);
        }

        private async Task<User> FindUserAsync(int userId)
            => await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == userId, p => p.Role)
               ?? throw new NotFoundException("User not found.");

        private async Task EnsureRoleExistsAsync(int roleId, CancellationToken cancellationToken)
        {
            if (!await _roleRepository.AnyAsync(p => p.RoleId == roleId, cancellationToken))
            {
                throw new BusinessRuleException("The selected role does not exist.");
            }
        }

        private async Task<IReadOnlyList<UserDto>> ToDtosAsync(IEnumerable<User> users)
        {
            var userList = users.OrderBy(u => u.FullName).ThenBy(u => u.UserId).ToList();
            var ids = userList.Select(u => u.UserId).ToList();
            var houses = await _houseRepository.GetWhere(p => ids.Contains(p.UserId));

            return userList.Select(u => new UserDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                RoleId = u.RoleId,
                RoleName = u.Role?.RoleName ?? string.Empty,
                IsActive = u.IsActive,
                EmailNotifications = u.EmailNotifications,
                HouseCount = houses.Count(h => h.UserId == u.UserId),
                CreatedAt = u.CreatedAt,
                LastLogin = u.LastLogin
            }).ToList();
        }
    }
}
