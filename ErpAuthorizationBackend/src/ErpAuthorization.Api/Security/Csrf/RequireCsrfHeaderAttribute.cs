using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ErpAuthorization.Api.Security.Csrf;

/// <summary>
/// CSRF protection for the cookie-based auth endpoints (login / refresh / logout).
/// </summary>
/// <remarks>
/// The refresh token is sent automatically by the browser as a cookie, so these endpoints must make sure the
/// request really comes from our Angular app. A custom header cannot be sent cross-site without a CORS
/// pre-flight, and only the configured Angular origins pass that pre-flight.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireCsrfHeaderAttribute : ActionFilterAttribute
{
    public const string HeaderName = "X-Requested-With";
    public const string ExpectedValue = "XMLHttpRequest";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var headers = context.HttpContext.Request.Headers;

        var hasHeader =
            headers.TryGetValue(HeaderName, out var value) &&
            string.Equals(value.ToString(), ExpectedValue, StringComparison.Ordinal);

        if (!hasHeader)
        {
            context.Result = new BadRequestObjectResult(new { message = $"Missing {HeaderName} header." });
        }
    }
}
