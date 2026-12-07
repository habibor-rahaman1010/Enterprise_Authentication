using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Features.UserAssignments;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

/// <summary>
/// The role OR role group a user holds.
/// </summary>
[ApiController]
[Route("api/authorization/users/{userId:guid}/assignment")]
[Authorize]
public sealed class UserAssignmentsController(IUserAssignmentService assignmentService) : ControllerBase
{
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.UserAssignmentManage)]
    public async Task<IActionResult> Get(Guid userId, CancellationToken cancellationToken)
    {
        return Ok(await assignmentService.GetAsync(userId, cancellationToken));
    }

    [HttpPut]
    [PermissionAuthorize(PermissionKeys.UserAssignmentManage)]
    public async Task<IActionResult> Assign(
        Guid userId,
        [FromBody] AssignUserAuthorizationRequest request,
        CancellationToken cancellationToken)
    {
        await assignmentService.AssignAsync(userId, request, cancellationToken);

        return Ok(new { message = "User authorization assigned successfully." });
    }

    [HttpDelete]
    [PermissionAuthorize(PermissionKeys.UserAssignmentManage)]
    public async Task<IActionResult> Remove(Guid userId, CancellationToken cancellationToken)
    {
        await assignmentService.RemoveAsync(userId, cancellationToken);
        return NoContent();
    }
}
