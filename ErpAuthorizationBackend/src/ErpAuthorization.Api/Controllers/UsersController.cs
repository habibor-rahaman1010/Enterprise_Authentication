using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Users;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

/// <summary>
/// User lifecycle: list, create, activate / deactivate, reset password, delete.
/// </summary>
[ApiController]
[Route("api/authorization/users")]
[Authorize]
public sealed class UsersController(IUserManagementService userService) : ControllerBase
{
    /// <summary>The user list is part of the access-assignment screen.</summary>
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.UserAssignmentManage)]
    public async Task<IActionResult> GetPaged([FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        return Ok(await userService.GetPagedAsync(query, cancellationToken));
    }

    [HttpPost]
    [PermissionAuthorize(PermissionKeys.UserCreate)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var id = await userService.CreateAsync(request, cancellationToken);

        return Created($"api/authorization/users/{id}", new { id, message = "User created successfully." });
    }

    [HttpPut("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.UserUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        await userService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/password")]
    [PermissionAuthorize(PermissionKeys.UserResetPassword)]
    public async Task<IActionResult> ResetPassword(
        Guid id,
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await userService.ResetPasswordAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.UserDelete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await userService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
