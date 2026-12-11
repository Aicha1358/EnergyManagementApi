using System.Security.Cryptography;
using System.Text;
using EnergyManagementApi.Business.Helpers;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Validation;
using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Dto.Auth;
using EnergyManagementApi.Common.Exceptions;
using EnergyManagementApi.Common.Model;
using EnergyManagementApi.Common.Settings;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace EnergyManagementApi.Business.Concrete
{
    public class AuthService : IAuthService
    {
        private const string InvalidCredentialsMessage = "Email or password is incorrect.";

        private readonly IGenericRepository<User> _userRepository;
        private readonly IGenericRepository<Role> _roleRepository;
        private readonly IGenericRepository<PasswordReset> _passwordResetRepository;
        private readonly IPermissionService _permissionService;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly TimeProvider _timeProvider;
        private readonly AppUrlOptions _appUrlOptions;
        private readonly PasswordResetOptions _passwordResetOptions;
        private readonly IValidator<LoginRequest> _loginValidator;
        private readonly IValidator<RegisterRequest> _registerValidator;
        private readonly IValidator<ForgotPasswordRequest> _forgotPasswordValidator;
        private readonly IValidator<ResetPasswordRequest> _resetPasswordValidator;

        public AuthService(
            IGenericRepository<User> userRepository,
            IGenericRepository<Role> roleRepository,
            IGenericRepository<PasswordReset> passwordResetRepository,
            IPermissionService permissionService,
            IPasswordHasher passwordHasher,
            ITokenService tokenService,
            IEmailService emailService,
            TimeProvider timeProvider,
            IOptions<AppUrlOptions> appUrlOptions,
            IOptions<PasswordResetOptions> passwordResetOptions,
            IValidator<LoginRequest> loginValidator,
            IValidator<RegisterRequest> registerValidator,
            IValidator<ForgotPasswordRequest> forgotPasswordValidator,
            IValidator<ResetPasswordRequest> resetPasswordValidator)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _passwordResetRepository = passwordResetRepository;
            _permissionService = permissionService;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _emailService = emailService;
            _timeProvider = timeProvider;
            _appUrlOptions = appUrlOptions.Value;
            _passwordResetOptions = passwordResetOptions.Value;
            _loginValidator = loginValidator;
            _registerValidator = registerValidator;
            _forgotPasswordValidator = forgotPasswordValidator;
            _resetPasswordValidator = resetPasswordValidator;
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            await _loginValidator.EnsureValidAsync(request, cancellationToken);

            var email = EmailHelper.Normalize(request.Email);
            var user = await _userRepository.GetFirstOrDefaultAsync(p => p.Email == email, p => p.Role);
            if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                throw new AuthenticationFailedException(InvalidCredentialsMessage);
            }

            if (!user.IsActive)
            {
                throw new ForbiddenException("This account has been deactivated.");
            }

            user.LastLogin = Now();
            await _userRepository.UpdateAsync(user, cancellationToken);

            return await BuildAuthResponseAsync(user, cancellationToken);
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            await _registerValidator.EnsureValidAsync(request, cancellationToken);

            var email = EmailHelper.Normalize(request.Email);
            if (await _userRepository.AnyAsync(p => p.Email == email, cancellationToken))
            {
                throw new ConflictException("An account with this email already exists.");
            }

            var homeownerRole = await _roleRepository.GetFirstOrDefaultAsync(p => p.RoleName == RoleNames.Homeowner)
                ?? throw new InvalidOperationException("Homeowner role is missing. Apply the database seed.");

            var user = new User
            {
                RoleId = homeownerRole.RoleId,
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                PasswordHash = _passwordHasher.Hash(request.Password),
                IsActive = true,
                EmailNotifications = true,
                CreatedAt = Now(),
                LastLogin = Now()
            };
            await _userRepository.InsertAsync(user, cancellationToken);
            user.Role = homeownerRole;

            return await BuildAuthResponseAsync(user, cancellationToken);
        }

        public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
        {
            await _forgotPasswordValidator.EnsureValidAsync(request, cancellationToken);

            // Always succeed from the caller's point of view, so the endpoint does not reveal which emails exist.
            var email = EmailHelper.Normalize(request.Email);
            var user = await _userRepository.GetFirstOrDefaultAsync(p => p.Email == email);
            if (user is null || !user.IsActive)
            {
                return;
            }

            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');

            await _passwordResetRepository.InsertAsync(new PasswordReset
            {
                UserId = user.UserId,
                TokenHash = HashToken(token),
                CreatedAt = Now(),
                ExpiresAt = Now().AddMinutes(_passwordResetOptions.TokenLifetimeMinutes)
            }, cancellationToken);

            var link = $"{_appUrlOptions.FrontendBaseUrl.TrimEnd('/')}/reset-password?token={token}";
            var body = $"<p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>" +
                       $"<p>Use the link below to set a new password. It expires in {_passwordResetOptions.TokenLifetimeMinutes} minutes and can be used once.</p>" +
                       $"<p><a href=\"{link}\">Reset my password</a></p>";
            await _emailService.SendAsync(user.Email, "EMS password reset", body, cancellationToken);
        }

        public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
        {
            await _resetPasswordValidator.EnsureValidAsync(request, cancellationToken);

            var tokenHash = HashToken(request.Token);
            var reset = await _passwordResetRepository.GetFirstOrDefaultAsync(p => p.TokenHash == tokenHash, p => p.User);
            var now = Now();
            if (reset?.User is null || reset.UsedAt is not null || reset.ExpiresAt < now)
            {
                throw new BusinessRuleException("The reset link is invalid or has expired.");
            }

            reset.UsedAt = now;
            reset.User.PasswordHash = _passwordHasher.Hash(request.NewPassword);
            await _passwordResetRepository.UpdateAsync(reset, cancellationToken);
        }

        public async Task<CurrentUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetFirstOrDefaultAsync(p => p.UserId == userId, p => p.Role)
                ?? throw new NotFoundException("User not found.");
            var permissions = await _permissionService.GetPermissionKeysAsync(user.RoleId, cancellationToken);
            return ToCurrentUserDto(user, permissions);
        }

        private async Task<AuthResponse> BuildAuthResponseAsync(User user, CancellationToken cancellationToken)
        {
            var permissions = await _permissionService.GetPermissionKeysAsync(user.RoleId, cancellationToken);
            var roleName = user.Role?.RoleName ?? string.Empty;
            var (accessToken, expiresAt) = _tokenService.CreateAccessToken(user, roleName, permissions);

            return new AuthResponse
            {
                AccessToken = accessToken,
                ExpiresAt = expiresAt,
                User = ToCurrentUserDto(user, permissions)
            };
        }

        private static CurrentUserDto ToCurrentUserDto(User user, IReadOnlyList<string> permissions) => new()
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            RoleName = user.Role?.RoleName ?? string.Empty,
            Permissions = permissions
        };

        private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;


        private static string HashToken(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
