using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Permissions;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

/// <summary>
/// The read-only permission catalog.
/// </summary>
[ApiController]
[Route("api/authorization/permissions")]
[Authorize]
public sealed class PermissionsController(IPermissionCatalogService permissionCatalog) : ControllerBase
{
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.PermissionList)]
    public async Task<IActionResult> GetPaged([FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        return Ok(await permissionCatalog.GetPagedAsync(query, cancellationToken));
    }
}
