using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

/// <summary>
/// Safe placeholder notifier until the Communication module email/SMS provider is wired.
/// Logs only non-sensitive operation metadata (never logs tokens, passwords, or secrets).
/// </summary>
public sealed class LoggingIdentityTokenNotifier : IIdentityTokenNotifier
{
    private readonly ILogger<LoggingIdentityTokenNotifier> _logger;

    public LoggingIdentityTokenNotifier(ILogger<LoggingIdentityTokenNotifier> logger)
    {
        _logger = logger;
    }

    public Task SendPasswordResetAsync(
        ApplicationUser user,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Password reset token generated for user {UserId}.", user.Id);
        return Task.CompletedTask;
    }

    public Task SendContactVerificationAsync(
        ApplicationUser user,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Contact verification token generated for user {UserId}.", user.Id);
        return Task.CompletedTask;
    }
}
