using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.Application;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RegisterStudentAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<TrainerRegistrationResponse> RegisterTrainerAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginStudentAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginTrainerAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default);
    Task<OperationMessageDto> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<OperationMessageDto> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<OperationMessageDto> VerifyContactAsync(VerifyContactRequest request, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSummaryDto>> GetTrainersAsync(TrainerApprovalStatus? status = null, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateUserAsync(string userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateUserStatusAsync(string userId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> ApproveTrainerAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> RejectTrainerAsync(string userId, RejectTrainerRequest? request = null, CancellationToken cancellationToken = default);
}

public interface ITokenService
{
    (string AccessToken, DateTimeOffset ExpiresAtUtc) CreateAccessToken(ApplicationUser user, IReadOnlyCollection<string> roles);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
}

/// <summary>
/// Abstraction for dispatching password-reset and contact-verification tokens
/// without coupling Identity to a specific email/SMS provider or leaking tokens in HTTP responses.
/// </summary>
public interface IIdentityTokenNotifier
{
    Task SendPasswordResetAsync(ApplicationUser user, string resetToken, CancellationToken cancellationToken = default);
    Task SendContactVerificationAsync(ApplicationUser user, string verificationToken, CancellationToken cancellationToken = default);
}
