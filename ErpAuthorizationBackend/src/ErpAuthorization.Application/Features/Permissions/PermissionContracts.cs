namespace ErpAuthorization.Application.Features.Permissions;

public sealed record PermissionListItem(
    Guid Id,
    string PermissionKey,
    string ModuleName,
    string ResourceName,
    string ActionName);
