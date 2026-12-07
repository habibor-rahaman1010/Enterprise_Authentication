namespace ErpAuthorization.Domain.Authorization;

/// <summary>
/// One effective permission of a user together with its widest data scope.
/// </summary>
public sealed record PermissionGrant(string PermissionKey, string DataScope);
