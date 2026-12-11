using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Dto.Profile;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;

namespace EnergyManagementApi.Business.Concrete
{
    public class ProfileService : IProfileService
    {
        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<House> _houseRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ICurrentUserService _currentUserService;
        private readonly IValidator<UpdateProfileRequest> _updateValidator;
        private readonly IValidator<ChangePasswordRequest> _passwordValidator;

        public ProfileService(
            IGenericRepository<User> userRepository,
            IGenericRepository<House> houseRepository,
            IPasswordHasher passwordHasher,
            ICurrentUserService currentUserService,
            IValidator<UpdateProfileRequest> updateValidator,
            IValidator<ChangePasswordRequest> passwordValidator)
        {
            _userRepository = userRepository;
            _houseRepository = houseRepository;
            _passwordHasher = passwordHasher;
            _currentUserService = currentUserService;
            _updateValidator = updateValidator;
            _passwordValidator = passwordValidator;
        }

        public async Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default)
        {
            var user = await FindCurrentUserAsync();
            var houses = await _houseRepository.GetWhere(p => p.UserId == user.UserId);

            return new ProfileDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                RoleName = user.Role?.RoleName ?? string.Empty,
                EmailNotifications = user.EmailNotifications,
                CreatedAt = user.CreatedAt,
                LastLogin = user.LastLogin,
                Houses = houses.OrderBy(h => h.HouseId)
                    .Select(h => new ProfileHouseDto { HouseId = h.HouseId, HouseName = h.HouseName, City = h.City })
                    .ToList()
            };
        }

        public async Task<ProfileDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default)
        {
            await _updateValidator.EnsureValidAsync(request, cancellationToken);
            var user = await FindCurrentUserAsync();

            user.FullName = request.FullName.Trim();
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            user.EmailNotifications = request.EmailNotifications;
            await _userRepository.UpdateAsync(user, cancellationToken);

            return await GetAsync(cancellationToken);
        }

        public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
        {
            await _passwordValidator.EnsureValidAsync(request, cancellationToken);
            var user = await FindCurrentUserAsync();

            if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            {
                throw new BusinessRuleException("The current password is incorrect.");
            }

            user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
            await _userRepository.UpdateAsync(user, cancellationToken);
        }

        private async Task<User> FindCurrentUserAsync()
        {
            var userId = _currentUserService.UserId;
            return await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == userId, p => p.Role)
                   ?? throw new NotFoundException("User not found.");
        }
    }
}
