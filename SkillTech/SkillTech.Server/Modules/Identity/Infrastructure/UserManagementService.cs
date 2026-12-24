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
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IdentityDbContext dbContext,
        ICurrentUser currentUser,
        IClock clock)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await QueryUsersAsync(_userManager.Users.AsNoTracking(), pageNumber, pageSize, cancellationToken);
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetTrainersAsync(
        TrainerApprovalStatus? status = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();

        if (status == TrainerApprovalStatus.None)
        {
            throw new AppException(AppError.Validation(
                "INVALID_TRAINER_STATUS_FILTER",
                "Status filter must be Pending, Approved, or Rejected."));
        }

        var query = _userManager.Users
            .AsNoTracking()
            .Where(u => status.HasValue
                ? u.TrainerApprovalStatus == status.Value
                : u.TrainerApprovalStatus != TrainerApprovalStatus.None);

        return await QueryUsersAsync(query, pageNumber, pageSize, cancellationToken);
    }

    private async Task<IReadOnlyList<UserSummaryDto>> QueryUsersAsync(
        IQueryable<ApplicationUser> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var safePage = pageNumber < 1 ? 1 : pageNumber;
        var safeSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var users = await query
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(cancellationToken);

        var result = new List<UserSummaryDto>(users.Count);
        foreach (var user in users)
        {
            var roles = (await _userManager.GetRolesAsync(user)).ToArray();
            result.Add(IdentityUserMapper.ToSummaryDto(user, roles));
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
        return IdentityUserMapper.ToSummaryDto(user, roles);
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
        return IdentityUserMapper.ToSummaryDto(user, roles);
    }

    public async Task<UserSummaryDto> UpdateUserStatusAsync(
        string userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = _clock.UtcNow;
        await _userManager.UpdateAsync(user);

        if (!request.IsActive)
        {
            await RevokeActiveRefreshTokensAsync(user.Id, "Account deactivated", cancellationToken);
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return IdentityUserMapper.ToSummaryDto(user, roles);
    }

    public async Task<UserSummaryDto> ApproveTrainerAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        if (user.TrainerApprovalStatus == TrainerApprovalStatus.None)
        {
            throw new AppException(AppError.Validation(
                "INVALID_TRAINER_APPLICATION",
                "This user has not submitted a trainer registration."));
        }

        var now = _clock.UtcNow;
        user.TrainerApprovalStatus = TrainerApprovalStatus.Approved;
        user.TrainerReviewedAtUtc = now;
        user.TrainerReviewedByUserId = _currentUser.UserId;
        user.TrainerRejectionReason = null;
        user.UpdatedAtUtc = now;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = updateResult.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new AppException(AppError.Validation("TRAINER_APPROVAL_FAILED", "Failed to update trainer status."), errors);
        }

        if (!await _roleManager.RoleExistsAsync(RoleNames.Trainer))
        {
            await _roleManager.CreateAsync(new ApplicationRole(RoleNames.Trainer, "Approved trainer role"));
        }

        if (!await _userManager.IsInRoleAsync(user, RoleNames.Trainer))
        {
            var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Trainer);
            if (!roleResult.Succeeded)
            {
                var errors = roleResult.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                throw new AppException(AppError.Validation("ROLE_ASSIGNMENT_FAILED", "Failed to assign Trainer role."), errors);
            }
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return IdentityUserMapper.ToSummaryDto(user, roles);
    }

    public async Task<UserSummaryDto> RejectTrainerAsync(
        string userId,
        RejectTrainerRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new AppException(AppError.NotFound("USER_NOT_FOUND", "User was not found."));

        if (user.TrainerApprovalStatus == TrainerApprovalStatus.None)
        {
            throw new AppException(AppError.Validation(
                "INVALID_TRAINER_APPLICATION",
                "This user has not submitted a trainer registration."));
        }

        var now = _clock.UtcNow;
        user.TrainerApprovalStatus = TrainerApprovalStatus.Rejected;
        user.TrainerReviewedAtUtc = now;
        user.TrainerReviewedByUserId = _currentUser.UserId;
        user.TrainerRejectionReason = string.IsNullOrWhiteSpace(request?.Reason) ? null : request.Reason.Trim();
        user.UpdatedAtUtc = now;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = updateResult.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new AppException(AppError.Validation("TRAINER_REJECTION_FAILED", "Failed to reject trainer."), errors);
        }

        if (await _userManager.IsInRoleAsync(user, RoleNames.Trainer))
        {
            await _userManager.RemoveFromRoleAsync(user, RoleNames.Trainer);
        }

        await RevokeActiveRefreshTokensAsync(user.Id, "Trainer rejected", cancellationToken);

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return IdentityUserMapper.ToSummaryDto(user, roles);
    }

    private async Task RevokeActiveRefreshTokensAsync(
        string userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var activeTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return;
        }

        var now = _clock.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = reason;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private void EnsureAdmin()
    {
        if (!_currentUser.Roles.Contains(RoleNames.Admin))
        {
            throw new AppException(AppError.Forbidden("FORBIDDEN", "Only administrators can perform this action."));
        }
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
}
