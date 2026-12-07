using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.AuditLogs;

namespace ErpAuthorization.Application.Abstractions.Persistence;

public interface IAuditLogRepository
{
    /// <summary>
    /// Writes a stand-alone audit entry (used for sign-in events).
    /// Management changes are audited inside their own repository transaction instead.
    /// </summary>
    Task WriteAsync(
        Guid? actorUserId,
        Guid? targetUserId,
        string action,
        string? details,
        CancellationToken cancellationToken);

    Task<PagedResult<AuditLogItem>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken);

    /// <summary>Distinct action names, used by the filter drop-down.</summary>
    Task<IReadOnlyList<string>> GetActionsAsync(CancellationToken cancellationToken);
}
