using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Shared.Clock;
using SkillTech.Server.Shared.Contracts;
using SkillTech.Server.Shared.Errors;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

public sealed class UserManagementService : IUserManagementService
{
    private const int MaxPageSize = 100;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        IdentityDbContext dbContext,
        ICurrentUser currentUser,
        IClock clock)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var safePage = pageNumber < 1 ? 1 : pageNumber;
        var safeSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(cancellationToken);

        var result = new List<UserSummaryDto>(users.Count);
        foreach (var user in users)
        {
            var roles = (await _userManager.GetRolesAsync(user)).ToArray();
            result.Add(MapUserSummary(user, roles));
        }

        return result;
    }

    public async Task<UserSummaryDto> GetUserByIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        EnsureAdminOrOwner(userId);

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return MapUserSummary(user, roles);
    }

    public async Task<UserSummaryDto> UpdateUserAsync(
        string userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdminOrOwner(userId);

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            user.DisplayName = request.DisplayName.Trim();
        }

        if (request.PhoneNumber is not null)
        {
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            user.TimeZoneId = request.TimeZoneId.Trim();
        }

        user.UpdatedAtUtc = _clock.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new AppException(AppError.Validation("USER_UPDATE_FAILED", "Failed to update user."), errors);
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return MapUserSummary(user, roles);
    }

    public async Task<UserSummaryDto> UpdateUserStatusAsync(
        string userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.Roles.Contains(RoleNames.Admin))
        {
            throw new AppException(AppError.Forbidden("FORBIDDEN", "Only administrators can change user status."));
        }

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = _clock.UtcNow;
        await _userManager.UpdateAsync(user);

        if (!request.IsActive)
        {
            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == user.Id && rt.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            var now = _clock.UtcNow;
            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "Account deactivated";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return MapUserSummary(user, roles);
    }

    private void EnsureAdminOrOwner(string targetUserId)
    {
        var isAdmin = _currentUser.Roles.Contains(RoleNames.Admin);
        var isOwner = string.Equals(_currentUser.UserId, targetUserId, StringComparison.Ordinal);

        if (!isAdmin && !isOwner)
        {
            throw new AppException(AppError.Forbidden("FORBIDDEN", "You do not have permission to access this user record."));
        }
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
