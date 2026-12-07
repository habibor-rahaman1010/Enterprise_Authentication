using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Roles;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

[ApiController]
[Route("api/authorization/roles")]
[Authorize]
public sealed class RolesController(IRoleService roleService) : ControllerBase
{
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.RoleList)]
    public async Task<IActionResult> GetPaged([FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        return Ok(await roleService.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.RoleList)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await roleService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [PermissionAuthorize(PermissionKeys.RoleCreate)]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var id = await roleService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, new { id, message = "Role created successfully." });
    }

    [HttpPut("{id:guid}")]
    [PermissionAuthorize(PermissionKeys.RoleUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        await roleService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }
}
