using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SkillTech.Server.Models;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.API;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AdminController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;

    public AdminController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserSummaryDto>>>> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var users = await _userManagementService.GetUsersAsync(pageNumber, pageSize, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<UserSummaryDto>>(users, GetTraceId()));
    }

    [HttpGet("trainers")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserSummaryDto>>>> GetTrainers(
        [FromQuery] TrainerApprovalStatus? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var trainers = await _userManagementService.GetTrainersAsync(status, pageNumber, pageSize, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<UserSummaryDto>>(trainers, GetTraceId()));
    }

    [HttpPost("trainers/{id}/approve")]
    [ProducesResponseType(typeof(ApiResponse<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserSummaryDto>>> ApproveTrainer(
        string id,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.ApproveTrainerAsync(id, cancellationToken);
        return Ok(new ApiResponse<UserSummaryDto>(user, GetTraceId()));
    }

    [HttpPost("trainers/{id}/reject")]
    [ProducesResponseType(typeof(ApiResponse<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserSummaryDto>>> RejectTrainer(
        string id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RejectTrainerRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManagementService.RejectTrainerAsync(id, request, cancellationToken);
        return Ok(new ApiResponse<UserSummaryDto>(user, GetTraceId()));
    }

    private string GetTraceId() => Activity.Current?.Id ?? HttpContext.TraceIdentifier;
}

