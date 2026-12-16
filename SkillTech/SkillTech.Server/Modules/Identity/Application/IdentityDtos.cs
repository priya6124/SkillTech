using System.ComponentModel.DataAnnotations;

namespace SkillTech.Server.Modules.Identity.Application;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [Required, MinLength(2), MaxLength(120)] string DisplayName,
    [Phone, MaxLength(32)] string? PhoneNumber = null,
    [MaxLength(64)] string? TimeZoneId = null);

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password);

public sealed record RefreshTokenRequest(
    [Required, MaxLength(512)] string RefreshToken);

public sealed record LogoutRequest(
    [Required, MaxLength(512)] string RefreshToken);

public sealed record ForgotPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email);

public sealed record ResetPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(1024)] string Token,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

public sealed record VerifyContactRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(1024)] string Token);

public sealed record UpdateUserRequest(
    [MinLength(2), MaxLength(120)] string? DisplayName = null,
    [Phone, MaxLength(32)] string? PhoneNumber = null,
    [MaxLength(64)] string? TimeZoneId = null);

public sealed record UpdateUserStatusRequest(
    bool IsActive);

public sealed record UserSummaryDto(
    string Id,
    string Email,
    string DisplayName,
    string? PhoneNumber,
    string TimeZoneId,
    bool IsActive,
    bool EmailConfirmed,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset CreatedAtUtc,
    string TrainerApprovalStatus = nameof(Domain.TrainerApprovalStatus.None));

public sealed record TrainerRegistrationResponse(
    UserSummaryDto User,
    string Message);

public sealed record RejectTrainerRequest(
    [MaxLength(500)] string? Reason = null);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    UserSummaryDto User);

public sealed record OperationMessageDto(string Message);
