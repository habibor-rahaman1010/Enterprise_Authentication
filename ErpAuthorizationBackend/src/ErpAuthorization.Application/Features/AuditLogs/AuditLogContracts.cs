using ErpAuthorization.Application.Common.Paging;

namespace ErpAuthorization.Application.Features.AuditLogs;

/// <summary>
/// Audit log list filters, bound from the query string.
/// </summary>
public sealed class AuditLogQuery : PageRequest
{
    public AuditLogQuery()
        : base(defaultPageSize: 20)
    {
    }

    /// <summary>Exact action name, e.g. "Role.Updated". Null means "all actions".</summary>
    public string? Action { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public string? NormalizedAction => string.IsNullOrWhiteSpace(Action) ? null : Action.Trim();
}

public sealed record AuditLogItem(
    long Id,
    Guid? ActorUserId,
    string? ActorUserName,
    Guid? TargetUserId,
    string? TargetUserName,
    string Action,
    string? Details,
    string? EntityName,
    DateTime CreatedAt);
