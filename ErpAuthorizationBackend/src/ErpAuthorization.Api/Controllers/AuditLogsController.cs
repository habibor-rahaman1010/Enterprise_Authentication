using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Features.AuditLogs;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

[ApiController]
[Route("api/authorization/audit-logs")]
[Authorize]
public sealed class AuditLogsController(IAuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    [PermissionAuthorize(PermissionKeys.AuditLogList)]
    public async Task<IActionResult> GetPaged([FromQuery] AuditLogQuery query, CancellationToken cancellationToken)
    {
        return Ok(await auditLogService.GetPagedAsync(query, cancellationToken));
    }

    /// <summary>Distinct action names, used by the filter drop-down.</summary>
    [HttpGet("actions")]
    [PermissionAuthorize(PermissionKeys.AuditLogList)]
    public async Task<IActionResult> GetActions(CancellationToken cancellationToken)
    {
        return Ok(await auditLogService.GetActionsAsync(cancellationToken));
    }
}
