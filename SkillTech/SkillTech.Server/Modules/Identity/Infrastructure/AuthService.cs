using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Shared.Clock;
using SkillTech.Server.Shared.Errors;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IdentityDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly IIdentityTokenNotifier _tokenNotifier;
    private readonly JwtOptions _jwtOptions;
    private readonly IClock _clock;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IdentityDbContext dbContext,
        ITokenService tokenService,
        IIdentityTokenNotifier tokenNotifier,
        IOptions<JwtOptions> jwtOptions,
        IClock clock)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _tokenNotifier = tokenNotifier;
        _jwtOptions = jwtOptions.Value;
        _clock = clock;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new AppException(AppError.Conflict("EMAIL_ALREADY_REGISTERED", "An account with this email already exists."));
        }

        var now = _clock.UtcNow;
        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            TimeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "UTC" : request.TimeZoneId.Trim(),
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw ToValidationException("REGISTRATION_FAILED", "User registration failed.", createResult.Errors);
        }

        // Self-registration always assigns the non-privileged Student role.
        if (!await _roleManager.RoleExistsAsync(RoleNames.Student))
        {
            await _roleManager.CreateAsync(new ApplicationRole(RoleNames.Student, "Default learner role"));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Student);
        if (!roleResult.Succeeded)
        {
            throw ToValidationException("ROLE_ASSIGNMENT_FAILED", "Failed to assign default role.", roleResult.Errors);
        }

        var verificationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        await _tokenNotifier.SendContactVerificationAsync(user, verificationToken, cancellationToken);

        return await IssueAuthResponseAsync(user, [RoleNames.Student], Guid.NewGuid(), cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null || !user.IsActive)
        {
            throw new AppException(AppError.Unauthorized("INVALID_CREDENTIALS", "Invalid email or password."));
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new AppException(AppError.Unauthorized("ACCOUNT_LOCKED", "Account is temporarily locked due to failed login attempts."));
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            throw new AppException(AppError.Unauthorized("INVALID_CREDENTIALS", "Invalid email or password."));
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return await IssueAuthResponseAsync(user, roles, Guid.NewGuid(), cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            throw new AppException(AppError.Unauthorized("INVALID_REFRESH_TOKEN", "Refresh token is invalid."));
        }

        // Reuse detection: if a previously rotated/revoked token is replayed, revoke the entire token family.
        if (storedToken.RevokedAtUtc is not null)
        {
            var familyTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.TokenFamilyId == storedToken.TokenFamilyId && rt.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in familyTokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "Refresh token reuse detected";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new AppException(AppError.Unauthorized("REFRESH_TOKEN_REUSED", "Refresh token has already been used or revoked."));
        }

        if (storedToken.IsExpired(now))
        {
            storedToken.RevokedAtUtc = now;
            storedToken.RevokedReason = "Expired";
            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new AppException(AppError.Unauthorized("REFRESH_TOKEN_EXPIRED", "Refresh token has expired."));
        }

        var user = await _userManager.FindByIdAsync(storedToken.UserId);
        if (user is null || !user.IsActive)
        {
            throw new AppException(AppError.Unauthorized("ACCOUNT_INACTIVE", "Account is inactive or unavailable."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        var (rawNewRefresh, newRefreshHash, newRefreshExpiresAt) = CreateRefreshTokenEntity(user.Id, storedToken.TokenFamilyId, now);

        storedToken.RevokedAtUtc = now;
        storedToken.RevokedReason = "Rotated";
        storedToken.ReplacedByTokenHash = newRefreshHash;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAt) = _tokenService.CreateAccessToken(user, roles);
        return new AuthResponse(
            accessToken,
            accessExpiresAt,
            rawNewRefresh,
            newRefreshExpiresAt,
            MapUserSummary(user, roles));
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is not null && storedToken.RevokedAtUtc is null)
        {
            storedToken.RevokedAtUtc = _clock.UtcNow;
            storedToken.RevokedReason = "User logout";
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<OperationMessageDto> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        // Always return a generic message to avoid user enumeration.
        if (user is not null && user.IsActive)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            await _tokenNotifier.SendPasswordResetAsync(user, token, cancellationToken);
        }

        return new OperationMessageDto("If an active account exists for that email, password reset instructions have been issued.");
    }

    public async Task<OperationMessageDto> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            throw new AppException(AppError.Validation("PASSWORD_RESET_FAILED", "Invalid password reset request."));
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            throw ToValidationException("PASSWORD_RESET_FAILED", "Password reset failed.", result.Errors);
        }

        // Revoke all active refresh tokens after password reset.
        var activeTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = "Password reset";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new OperationMessageDto("Password has been reset successfully.");
    }

    public async Task<OperationMessageDto> VerifyContactAsync(
        VerifyContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            throw new AppException(AppError.Validation("CONTACT_VERIFICATION_FAILED", "Invalid verification request."));
        }

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            throw ToValidationException("CONTACT_VERIFICATION_FAILED", "Contact verification failed.", result.Errors);
        }

        var now = _clock.UtcNow;
        user.ContactVerifiedAtUtc = now;
        user.UpdatedAtUtc = now;
        await _userManager.UpdateAsync(user);

        return new OperationMessageDto("Contact verified successfully.");
    }

    private async Task<AuthResponse> IssueAuthResponseAsync(
        ApplicationUser user,
        IReadOnlyCollection<string> roles,
        Guid tokenFamilyId,
        CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var (accessToken, accessExpiresAt) = _tokenService.CreateAccessToken(user, roles);
        var (rawRefresh, _, refreshExpiresAt) = CreateRefreshTokenEntity(user.Id, tokenFamilyId, now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refreshExpiresAt,
            MapUserSummary(user, roles));
    }

    private (string RawToken, string TokenHash, DateTimeOffset ExpiresAtUtc) CreateRefreshTokenEntity(
        string userId,
        Guid tokenFamilyId,
        DateTimeOffset now)
    {
        var rawToken = _tokenService.GenerateRefreshToken();
        var tokenHash = _tokenService.HashToken(rawToken);
        var days = _jwtOptions.RefreshTokenDays > 0 ? _jwtOptions.RefreshTokenDays : 7;
        var expiresAt = now.AddDays(days);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            TokenFamilyId = tokenFamilyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAt
        });

        return (rawToken, tokenHash, expiresAt);
    }

    private static AppException ToValidationException(
        string code,
        string message,
        IEnumerable<IdentityError> identityErrors)
    {
        var errors = identityErrors
            .GroupBy(e => string.IsNullOrWhiteSpace(e.Code) ? "Identity" : e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new AppException(AppError.Validation(code, message), errors);
    }

    private static UserSummaryDto MapUserSummary(ApplicationUser user, IReadOnlyCollection<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.PhoneNumber,
            user.TimeZoneId,
            user.IsActive,
            user.EmailConfirmed,
            roles,
            user.CreatedAtUtc);
}
