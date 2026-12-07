using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Security;

namespace ErpAuthorization.Application.Features.UserAssignments;

public interface IUserAssignmentService
{
    /// <exception cref="NotFoundException"/>
    Task<UserAuthorizationAssignmentView> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task AssignAsync(Guid userId, AssignUserAuthorizationRequest request, CancellationToken cancellationToken);

    /// <exception cref="NotFoundException"/>
    Task RemoveAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>
/// Gives a user exactly one role OR one role group. The user's browser is updated in real time.
/// </summary>
public sealed class UserAssignmentService(
    IUserAssignmentRepository assignments,
    ICurrentUser currentUser,
    IOutboxSignal outboxSignal) : IUserAssignmentService
{
    public async Task<UserAuthorizationAssignmentView> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var assignment = await assignments.GetAsync(userId, cancellationToken);

        return assignment ?? throw new NotFoundException("User authorization assignment not found.");
    }

    public async Task AssignAsync(
        Guid userId,
        AssignUserAuthorizationRequest request,
        CancellationToken cancellationToken)
    {
        var hasRole = request.RoleId is not null;
        var hasGroup = request.RoleGroupId is not null;

        if (hasRole == hasGroup)
        {
            throw new ValidationException("Exactly one of RoleId or RoleGroupId is required.");
        }

        await assignments.AssignAsync(
            userId,
            request.RoleId,
            request.RoleGroupId,
            currentUser.UserId,
            cancellationToken);

        outboxSignal.Notify();
    }

    public async Task RemoveAsync(Guid userId, CancellationToken cancellationToken)
    {
        var removed = await assignments.RemoveAsync(userId, currentUser.UserId, cancellationToken);

        if (!removed)
        {
            throw new NotFoundException("User authorization assignment not found.");
        }

        outboxSignal.Notify();
    }
}
