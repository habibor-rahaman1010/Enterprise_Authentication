using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Abstractions.Security;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Validation;
using ErpAuthorization.Application.Features.Users;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Domain.Authentication;
using ErpAuthorization.Domain.Users;

namespace ErpAuthorization.Application.Features.Authentication;

/// <summary>
/// Sign-in, token refresh (with rotation + reuse detection) and sign-out.
/// </summary>
public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IAuditLogRepository auditLog,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IUserPermissionCache permissionCache,
    IOutboxSignal outboxSignal) : IAuthService
{
    private const int MaxAuditedUserNameLength = 150;

    public async Task<LoginResult?> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByUserNameAsync(request.UserName, cancellationToken);

        var credentialsAreValid =
            user is not null &&
            user.IsActive &&
            passwordHasher.Verify(user.PasswordHash, request.Password);

        if (!credentialsAreValid)
        {
            var details = $"{Truncate(request.UserName)} ({ipAddress})";
            await auditLog.WriteAsync(user?.Id, null, AuditActions.LoginFailed, details, cancellationToken);
            return null;
        }

        var tokens = await IssueTokensAsync(user!, ipAddress, cancellationToken);

        // Warm the permission cache so the first API call after login is fast.
        await permissionCache.GetAsync(user!.Id, cancellationToken);

        await auditLog.WriteAsync(user.Id, null, AuditActions.LoginSucceeded, ipAddress, cancellationToken);

        return new LoginResult(user.Id, tokens);
    }

    public async Task<Guid> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var userName = request.UserName?.Trim() ?? string.Empty;

        var validationError =
            UserInputValidator.ValidateUserName(userName) ??
            UserInputValidator.ValidatePassword(request.Password);

        if (validationError is not null)
        {
            throw new ValidationException(validationError);
        }

        // No role and no role group: a self-registered user can sign in but has no permissions
        // until an administrator assigns access.
        var newUser = new NewUser(
            Id: Guid.NewGuid(),
            UserName: userName,
            PasswordHash: passwordHasher.Hash(request.Password),
            RoleId: null,
            RoleGroupId: null);

        // The user created their own account, so they are also the actor in the audit log.
        await users.CreateAsync(newUser, actorId: newUser.Id, cancellationToken);

        // Lets the admins' user list refresh live.
        outboxSignal.Notify();

        return newUser.Id;
    }

    public async Task<TokenPair?> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var hash = tokenService.HashRefreshToken(refreshToken);
        var current = await refreshTokens.FindByHashAsync(hash, cancellationToken);

        if (current is null)
        {
            return null;
        }

        // A revoked token was used again: it was probably stolen. Revoke the whole session family.
        if (current.IsRevoked)
        {
            await refreshTokens.RevokeAllForUserAsync(current.UserId, cancellationToken);
            return null;
        }

        if (current.IsExpired(DateTime.UtcNow))
        {
            return null;
        }

        var user = await users.FindByIdAsync(current.UserId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var tokens = tokenService.CreateTokenPair(user);
        var replacement = CreateRefreshTokenRecord(user, tokens, ipAddress);

        var rotated = await refreshTokens.RotateAsync(current, replacement, cancellationToken);

        return rotated ? tokens : null;
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = tokenService.HashRefreshToken(refreshToken);
        var token = await refreshTokens.FindByHashAsync(hash, cancellationToken);

        if (token is null)
        {
            return;
        }

        await refreshTokens.RevokeAllForUserAsync(token.UserId, cancellationToken);
        await auditLog.WriteAsync(token.UserId, null, AuditActions.Logout, null, cancellationToken);
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var snapshot = await permissionCache.GetAsync(userId, cancellationToken);

        var permissions = snapshot?.Permissions
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];

        IReadOnlyDictionary<string, string> scopes = snapshot?.Scopes ?? new Dictionary<string, string>();

        return new CurrentUserResponse(userId, user.UserName, snapshot?.Version ?? 0, permissions, scopes);
    }

    private async Task<TokenPair> IssueTokensAsync(
        UserAccount user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var tokens = tokenService.CreateTokenPair(user);
        var record = CreateRefreshTokenRecord(user, tokens, ipAddress);

        await refreshTokens.AddAsync(record, cancellationToken);

        return tokens;
    }

    private RefreshToken CreateRefreshTokenRecord(UserAccount user, TokenPair tokens, string? ipAddress)
    {
        return new RefreshToken(
            Id: Guid.NewGuid(),
            UserId: user.Id,
            TokenHash: tokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt: tokens.RefreshTokenExpiresAt,
            ReplacedByTokenId: null,
            RevokedAt: null,
            CreatedByIp: ipAddress);
    }

    private static string Truncate(string? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        return value.Length > MaxAuditedUserNameLength
            ? value[..MaxAuditedUserNameLength]
            : value;
    }
}
