using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.RoleGroups;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

[ApiController]
[Route("api/authorization/role-groups")]
[Authorize]
public sealed class RoleGroupsController(IRoleGroupService roleGroupService) : ControllerBase
{
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.RoleGroupList)]
    public async Task<IActionResult> GetPaged([FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        return Ok(await roleGroupService.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.RoleGroupList)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await roleGroupService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [PermissionAuthorize(PermissionKeys.RoleGroupCreate)]
    public async Task<IActionResult> Create(
        [FromBody] CreateRoleGroupRequest request,
        CancellationToken cancellationToken)
    {
        var id = await roleGroupService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, new { id, message = "Role group created successfully." });
    }

    [HttpPut("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.RoleGroupUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateRoleGroupRequest request,
        CancellationToken cancellationToken)
    {
        await roleGroupService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }
}
