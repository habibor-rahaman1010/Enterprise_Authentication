using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpAuthorization.Api.Controllers;

/// <summary>
/// A sample business endpoint, used by the dashboard to show permissions changing live.
/// </summary>
[ApiController]
[Route("api/demo")]
public sealed class DemoController : ControllerBase
{
    [HttpPut("update-pi")]
    [PermissionAuthorize(PermissionKeys.ProformaInvoiceUpdate)]
    public IActionResult UpdateProformaInvoice()
    {
        return Ok(new { message = "Permission granted." });
    }
}
