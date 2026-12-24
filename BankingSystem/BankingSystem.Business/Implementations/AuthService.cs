using BankingSystem.Business.DTOs.AuthDTOs;
using BankingSystem.Business.DTOs.TokenDtos;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace BankingSystem.Business.Implementations
{
    public class AuthService : IAuthService
    {
        private const string CustomerRole = "Customer";
        private const string SecurityStampClaimType = "security_stamp";
        private const int AccessTokenLifetimeMinutes = 30;
        private const int RefreshTokenLifetimeDays = 7;
        private const int MinSecretKeyBytes = 32;

        private const string InvalidResetMessage = "Invalid or expired password reset request.";

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ICurrentUserService _currentUser;
        private readonly IAccountEmails _emails;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IConfiguration configuration,
            ICurrentUserService currentUser,
            IAccountEmails emails,
            TimeProvider timeProvider,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _currentUser = currentUser;
            _emails = emails;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        // ───────────────────────────── Register ─────────────────────────────

        public async Task RegisterAsync(UserRegisterDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.Birthday.Date >= UtcNow.Date)
                throw new BusinessValidationException("Invalid birth date");

            var usedEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (usedEmail != null)
                throw new ConflictException("This email is already used");

            var phoneInUse = await _userManager.Users
                .AnyAsync(x => x.PhoneNumber == dto.PhoneNumber, cancellationToken);
            if (phoneInUse)
                throw new ConflictException("This phone number is already used");

            var appUser = new AppUser
            {
                Email = dto.Email,
                Birthday = DateTime.SpecifyKind(dto.Birthday.Date, DateTimeKind.Utc),
                FullName = dto.FullName,
                PhoneNumber = dto.PhoneNumber,
                UserName = dto.Email,
            };

            var result = await _userManager.CreateAsync(appUser, dto.Password);
            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Registration failed for {MaskedEmail}: {ErrorCodes}",
                    MaskEmail(dto.Email), ErrorCodes(result));

                throw new BusinessValidationException($"Registration failed: {Describe(result)}");
            }

            await AssignCustomerRoleOrRollbackAsync(appUser);

            _logger.LogInformation("User {UserId} registered", appUser.Id);

            await _emails.SendConfirmationLinkAsync(appUser);
        }

        // ────────────────────────────── Login ──────────────────────────────

        public async Task<TokenResponseDto> LoginAsync(UserLoginDto dto, CancellationToken cancellationToken = default)
        {
            var appUser = await _userManager.FindByEmailAsync(dto.Email);
            if (appUser == null)
            {
                _userManager.PasswordHasher.HashPassword(new AppUser(), dto.Password);

                _logger.LogWarning("Failed login: unknown email {MaskedEmail}", MaskEmail(dto.Email));
                throw new UnauthorizedException("Invalid credentials");
            }

            var result = await _signInManager.CheckPasswordSignInAsync(appUser, dto.Password, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                    _logger.LogWarning("Failed login: account of user {UserId} is locked out", appUser.Id);
                else if (result.IsNotAllowed)
                    _logger.LogWarning("Failed login: user {UserId} is not allowed to sign in (e.g. unconfirmed account)", appUser.Id);
                else
                    _logger.LogWarning("Failed login: wrong password for user {UserId}", appUser.Id);

                throw new UnauthorizedException("Invalid credentials");
            }

            var token = await IssueTokensAsync(appUser);

            _logger.LogInformation("User {UserId} logged in", appUser.Id);
            return token;
        }

        // ──────────────────────────── Refresh token ────────────────────────────

        public async Task<TokenResponseDto> RefreshTokenAsync(RefreshTokenDto dto, CancellationToken cancellationToken = default)
        {
            var principal = GetPrincipalFromExpiredToken(dto.AccessToken);
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedException("Invalid token");

            var appUser = await _userManager.FindByIdAsync(userId);
            if (appUser == null || !IsRefreshTokenValid(appUser, dto.RefreshToken))
            {
                _logger.LogWarning("Rejected refresh token for user {UserId}: unknown, expired or already rotated", userId);
                throw new UnauthorizedException("Invalid or expired refresh token");
            }

            // A session issued before the phone number, password or roles changed must not come back through a refresh.
            if (principal.FindFirstValue(SecurityStampClaimType) != appUser.SecurityStamp)
            {
                _logger.LogWarning("Refresh refused: the security stamp of user {UserId} has changed", appUser.Id);
                throw new UnauthorizedException("Invalid or expired refresh token");
            }

            // Only deactivation ends a session. The temporary lockout after wrong passwords does not, otherwise anyone
            // who knows a customer's email could log them out.
            if (appUser.IsDeactivated)
            {
                _logger.LogWarning("Refresh refused: account of user {UserId} is deactivated", appUser.Id);
                throw new UnauthorizedException("Invalid or expired refresh token");
            }

            var token = await IssueTokensAsync(appUser);

            _logger.LogInformation("Tokens refreshed for user {UserId}", appUser.Id);
            return token;
        }

        // ───────────────────────────── Logout ─────────────────────────────

        public async Task LogoutAsync(string userId, CancellationToken cancellationToken = default)
        {
            EnsureSelf(userId);

            var appUser = await _userManager.FindByIdAsync(userId)
                ?? throw new NotFoundException("User not found");

            var result = await RevokeRefreshTokenAsync(appUser);
            if (!result.Succeeded)
                throw new InvalidOperationException("Logout could not be completed.");

            _logger.LogInformation("User {UserId} logged out", userId);
        }

        // ─────────────────────────── Password flows ───────────────────────────

        public async Task ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken cancellationToken = default)
        {
            EnsureSelf(userId);

            if (dto.NewPassword != dto.ConfirmNewPassword)
                throw new BusinessValidationException("New password and confirmation do not match");

            var appUser = await _userManager.FindByIdAsync(userId)
                ?? throw new NotFoundException("User not found");

            var check = await _signInManager.CheckPasswordSignInAsync(appUser, dto.CurrentPassword, lockoutOnFailure: true);
            if (!check.Succeeded)
            {
                _logger.LogWarning(
                    "Password change rejected for user {UserId}: current password check failed (locked out: {IsLockedOut})",
                    userId, check.IsLockedOut);

                throw new BusinessValidationException(check.IsLockedOut
                    ? "Too many failed attempts. Try again later."
                    : "Current password is incorrect.");
            }

            var result = await _userManager.ChangePasswordAsync(appUser, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Password change failed for user {UserId}: {ErrorCodes}", userId, ErrorCodes(result));
                throw new BusinessValidationException($"Failed to change password: {Describe(result)}");
            }

            await RevokeAfterPasswordChangeAsync(appUser);

            _logger.LogInformation("Password changed for user {UserId}", userId);

            _emails.SendPasswordChangedNotice(appUser);
        }

        public async Task ForgotPasswordAsync(ForgotPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var appUser = await _userManager.FindByEmailAsync(dto.Email);

            if (appUser == null)
            {
                _logger.LogInformation("Password reset requested for unknown email {MaskedEmail}", MaskEmail(dto.Email));
                return;
            }

            if (appUser.IsDeactivated)
            {
                _logger.LogWarning("Password reset requested for deactivated user {UserId}; no email sent", appUser.Id);
                return;
            }

            var sent = await _emails.SendPasswordResetLinkAsync(appUser);

            _logger.LogInformation("Password reset requested for user {UserId} (new link: {LinkCreated})", appUser.Id, sent);
        }

        public async Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.NewPassword != dto.ConfirmNewPassword)
                throw new BusinessValidationException("New password and confirmation do not match");

            var appUser = await _userManager.FindByEmailAsync(dto.Email);
            if (appUser == null || appUser.IsDeactivated)
            {
                _logger.LogWarning("Password reset attempted for unknown or deactivated email {MaskedEmail}", MaskEmail(dto.Email));
                throw new BadRequestException(InvalidResetMessage);
            }

            var result = await _userManager.ResetPasswordAsync(appUser, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "InvalidToken"))
                {
                    _logger.LogWarning("Password reset rejected for user {UserId}: invalid or expired token", appUser.Id);
                    throw new BadRequestException(InvalidResetMessage);
                }

                throw new BusinessValidationException($"Failed to reset password: {Describe(result)}");
            }

            await RevokeAfterPasswordChangeAsync(appUser);

            // The customer has proved who they are, so a lockout from earlier wrong passwords no longer applies.
            await _userManager.ResetAccessFailedCountAsync(appUser);
            await _userManager.SetLockoutEndDateAsync(appUser, null);

            _logger.LogInformation("Password reset completed for user {UserId}", appUser.Id);

            _emails.SendPasswordChangedNotice(appUser);
        }

        public async Task ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default)
        {
            var appUser = await _userManager.FindByIdAsync(dto.UserId);
            if (appUser == null)
                throw new BusinessValidationException("Failed to confirm email");

            var result = await _userManager.ConfirmEmailAsync(appUser, dto.Token);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Email confirmation failed for user {UserId}: {ErrorCodes}", appUser.Id, ErrorCodes(result));
                throw new BusinessValidationException("Failed to confirm email");
            }

            _logger.LogInformation("Email confirmed for user {UserId}", appUser.Id);
        }

        public async Task ResendConfirmationAsync(string userId, CancellationToken cancellationToken = default)
        {
            EnsureSelf(userId);

            var appUser = await _userManager.FindByIdAsync(userId)
                ?? throw new NotFoundException("User not found");

            if (appUser.EmailConfirmed)
                throw new ConflictException("Your email address is already confirmed.");

            if (!await _emails.SendConfirmationLinkAsync(appUser))
                throw new ConflictException("We sent you a link less than a minute ago. Check your inbox or try again shortly.");

            _logger.LogInformation("Confirmation link sent again to user {UserId}", userId);
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private async Task AssignCustomerRoleOrRollbackAsync(AppUser appUser)
        {
            IdentityResult roleResult;
            try
            {
                roleResult = await _userManager.AddToRoleAsync(appUser, CustomerRole);
            }
            catch (InvalidOperationException ex)
            {
                roleResult = IdentityResult.Failed(new IdentityError { Code = "RoleMissing", Description = ex.Message });
            }

            if (roleResult.Succeeded)
                return;

            _logger.LogError(
                "Could not assign role {Role} to new user {UserId}: {ErrorCodes}. Rolling the registration back",
                CustomerRole, appUser.Id, ErrorCodes(roleResult));

            var deleteResult = await _userManager.DeleteAsync(appUser);
            if (!deleteResult.Succeeded)
                _logger.LogCritical("Rollback failed: user {UserId} exists without a role", appUser.Id);

            throw new InvalidOperationException("Registration could not be completed.");
        }

        private async Task<TokenResponseDto> IssueTokensAsync(AppUser appUser)
        {
            var roles = await _userManager.GetRolesAsync(appUser);
            var token = GenerateToken(appUser, roles);

            appUser.RefreshToken = HashToken(token.RefreshToken);
            appUser.RefreshTokenExpiryTime = UtcNow.AddDays(RefreshTokenLifetimeDays);

            var result = await _userManager.UpdateAsync(appUser);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "ConcurrencyFailure"))
                {
                    _logger.LogWarning("Concurrent token rotation detected for user {UserId}", appUser.Id);
                    throw new UnauthorizedException("Invalid or expired refresh token");
                }

                _logger.LogError("Failed to save refresh token for user {UserId}: {ErrorCodes}", appUser.Id, ErrorCodes(result));
                throw new InvalidOperationException("The session could not be created.");
            }

            return token;
        }

        private TokenResponseDto GenerateToken(AppUser appUser, IList<string> roles)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, appUser.Id),
                new(ClaimTypes.Name, appUser.FullName),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(SecurityStampClaimType, appUser.SecurityStamp ?? string.Empty),
            };
            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var signingCredentials = new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256);

            var now = UtcNow;
            var expiresAt = now.AddMinutes(AccessTokenLifetimeMinutes);

            var jwtSecurityToken = new JwtSecurityToken(
                issuer: _configuration["JWT:issuer"],
                audience: _configuration["JWT:audience"],
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: signingCredentials);

            var accessToken = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
            var refreshToken = GenerateRefreshToken();

            return new TokenResponseDto(accessToken, expiresAt, refreshToken);
        }

        private bool IsRefreshTokenValid(AppUser appUser, string providedRefreshToken)
        {
            if (string.IsNullOrEmpty(appUser.RefreshToken) || string.IsNullOrEmpty(providedRefreshToken))
                return false;

            if (appUser.RefreshTokenExpiryTime is null || appUser.RefreshTokenExpiryTime <= UtcNow)
                return false;

            var stored = Encoding.UTF8.GetBytes(appUser.RefreshToken);
            var provided = Encoding.UTF8.GetBytes(HashToken(providedRefreshToken));

            return CryptographicOperations.FixedTimeEquals(stored, provided);
        }

        private async Task<IdentityResult> RevokeRefreshTokenAsync(AppUser appUser)
        {
            appUser.RefreshToken = null;
            appUser.RefreshTokenExpiryTime = null;
            return await _userManager.UpdateAsync(appUser);
        }

        private async Task RevokeAfterPasswordChangeAsync(AppUser appUser)
        {
            var result = await RevokeRefreshTokenAsync(appUser);
            if (!result.Succeeded)
                _logger.LogError("Could not revoke refresh token of user {UserId} after a password change: {ErrorCodes}",
                    appUser.Id, ErrorCodes(result));
        }

        private void EnsureSelf(string userId)
        {
            if (userId == _currentUser.UserId)
                return;

            _logger.LogWarning(
                "Access denied: user {UserId} attempted an account action on behalf of user {TargetUserId}",
                _currentUser.UserId, userId);

            throw new ForbiddenException("You can only perform this action for your own account.");
        }

        private SymmetricSecurityKey GetSigningKey()
        {
            var secretKey = _configuration["JWT:secretKey"]
                ?? throw new InvalidOperationException("JWT:secretKey is not configured");

            var keyBytes = Encoding.UTF8.GetBytes(secretKey);
            if (keyBytes.Length < MinSecretKeyBytes)
                throw new InvalidOperationException($"JWT:secretKey must be at least {MinSecretKeyBytes} bytes long.");

            return new SymmetricSecurityKey(keyBytes);
        }

        private static string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            RandomNumberGenerator.Fill(randomBytes);
            return Convert.ToBase64String(randomBytes);
        }

        private static string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _configuration["JWT:issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["JWT:audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = GetSigningKey(),
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ValidateLifetime = false
            };

            try
            {
                return new JwtSecurityTokenHandler().ValidateToken(token, validationParameters, out _);
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
            {
                _logger.LogWarning("Rejected an invalid access token during refresh ({Reason})", ex.GetType().Name);
                throw new UnauthorizedException("Invalid token");
            }
        }

        private static string Describe(IdentityResult result) =>
            string.Join("; ", result.Errors.Select(e => e.Description));

        private static string ErrorCodes(IdentityResult result) =>
            string.Join(", ", result.Errors.Select(e => e.Code));

        private static string MaskEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "(empty)";

            var at = email.IndexOf('@');
            return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
        }
    }
}