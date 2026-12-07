using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Paging;

namespace ErpAuthorization.Application.Features.AuditLogs;

public interface IAuditLogService
{
    Task<PagedResult<AuditLogItem>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetActionsAsync(CancellationToken cancellationToken);
}

public sealed class AuditLogService(IAuditLogRepository auditLog) : IAuditLogService
{
    public Task<PagedResult<AuditLogItem>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken)
    {
        return auditLog.GetPagedAsync(query, cancellationToken);
    }

    public Task<IReadOnlyList<string>> GetActionsAsync(CancellationToken cancellationToken)
    {
        return auditLog.GetActionsAsync(cancellationToken);
    }
}
