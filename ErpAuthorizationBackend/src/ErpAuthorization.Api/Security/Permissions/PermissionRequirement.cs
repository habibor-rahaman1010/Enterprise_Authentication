using Microsoft.AspNetCore.Authorization;

namespace ErpAuthorization.Api.Security.Permissions;

public sealed record PermissionRequirement(string PermissionKey) : IAuthorizationRequirement;
