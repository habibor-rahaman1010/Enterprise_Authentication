namespace ErpAuthorization.Api;

/// <summary>
/// Names and paths shared by the service registration and the request pipeline.
/// </summary>
public static class ApiEndpoints
{
    public const string AngularCorsPolicy = "Angular";

    /// <summary>All SignalR hubs live under this prefix.</summary>
    public const string HubsPathPrefix = "/hubs";

    public const string AuthorizationHub = "/hubs/authorization";
}
