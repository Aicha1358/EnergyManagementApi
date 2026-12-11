using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.Common.Settings;
using EnergyManagementApi.DataAccess.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnergyManagementApi.Business.Concrete
{
    /// <summary>
    /// Creates the first admin account from configuration when the database has no admin yet.
    /// </summary>
    public class AdminAccountSeeder : IAdminAccountSeeder
    {
        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<Role> _roleRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly TimeProvider _timeProvider;
        private readonly AdminSeedOptions _adminSeedOptions;
        private readonly ILogger<AdminAccountSeeder> _logger;

        public AdminAccountSeeder(
            IGenericRepository<User> userRepository,
            IGenericRepository<Role> roleRepository,
            IPasswordHasher passwordHasher,
            TimeProvider timeProvider,
            IOptions<AdminSeedOptions> adminSeedOptions,
            ILogger<AdminAccountSeeder> logger)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _passwordHasher = passwordHasher;
            _timeProvider = timeProvider;
            _adminSeedOptions = adminSeedOptions.Value;
            _logger = logger;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            var adminRole = await _roleRepository.GetFirstOrDefaultAsync(p => p.RoleName == RoleNames.Admin);
            if (adminRole is null)
            {
                _logger.LogWarning("Admin role not found; skipping admin account seed.");
                return;
            }

            if (await _userRepository.AnyAsync(p => p.RoleId == adminRole.RoleId, cancellationToken))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_adminSeedOptions.Email) || string.IsNullOrWhiteSpace(_adminSeedOptions.Password))
            {
                _logger.LogWarning("No admin account exists and AdminSeed:Email / AdminSeed:Password are not configured.");
                return;
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            await _userRepository.InsertAsync(new User
            {
                RoleId = adminRole.RoleId,
                FullName = _adminSeedOptions.FullName,
                Email = _adminSeedOptions.Email.Trim().ToLowerInvariant(),
                PasswordHash = _passwordHasher.Hash(_adminSeedOptions.Password),
                IsActive = true,
                EmailNotifications = false,
                CreatedAt = now
            }, cancellationToken);

            _logger.LogInformation("Admin account {Email} created.", _adminSeedOptions.Email);
        }
    }
}
