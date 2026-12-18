using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

internal static class IdentityUserMapper
{
    public static UserSummaryDto ToSummaryDto(ApplicationUser user, IReadOnlyCollection<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.PhoneNumber,
            user.TimeZoneId,
            user.IsActive,
            user.EmailConfirmed,
            roles,
            user.CreatedAtUtc,
            user.TrainerApprovalStatus.ToString());
}

