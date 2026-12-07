using Dapper;
using ErpAuthorization.Application.Abstractions.Security;
using ErpAuthorization.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ErpAuthorization.Infrastructure.Seeding;

/// <summary>
/// Bound from the "Bootstrap" configuration section. Leave both values EMPTY in production.
/// </summary>
public sealed class BootstrapAdminOptions
{
    public const string SectionName = "Bootstrap";

    public string? AdminUserName { get; set; }

    public string? AdminPassword { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AdminUserName) && !string.IsNullOrWhiteSpace(AdminPassword);
}

/// <summary>
/// Optional first-run helper. When Bootstrap:AdminUserName and Bootstrap:AdminPassword are configured and the
/// user does not exist yet, it creates the user and assigns the SYSTEM_ADMIN role seeded by 002_Seed.sql.
/// </summary>
internal sealed class BootstrapAdminSeeder(
    IServiceScopeFactory scopeFactory,
    IOptions<BootstrapAdminOptions> options,
    ILogger<BootstrapAdminSeeder> logger) : IHostedService
{
    /// <summary>Id of the SYSTEM_ADMIN role in Database/002_Seed.sql.</summary>
    private static readonly Guid SystemAdminRoleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (!settings.IsConfigured)
        {
            return;
        }

        try
        {
            var created = await CreateAdminIfMissingAsync(settings.AdminUserName!, settings.AdminPassword!, cancellationToken);

            if (created)
            {
                logger.LogWarning(
                    "Bootstrap administrator '{User}' created. Remove the Bootstrap settings in production.",
                    settings.AdminUserName);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Bootstrap admin seeding skipped (is the database created?)");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<bool> CreateAdminIfMissingAsync(
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var connectionFactory = scope.ServiceProvider.GetRequiredService<ISqlConnectionFactory>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var existingCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(1) FROM dbo.Users WHERE UserName = @userName",
            new { userName },
            cancellationToken: cancellationToken));

        if (existingCount > 0)
        {
            return false;
        }

        var userId = Guid.NewGuid();
        var passwordHash = passwordHasher.Hash(password);

        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT dbo.Users (Id, UserName, PasswordHash) VALUES (@userId, @userName, @passwordHash);",
            new { userId, userName, passwordHash },
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.Roles WHERE Id = @roleId)
                INSERT dbo.UserAuthorizationAssignments (UserId, RoleId) VALUES (@userId, @roleId);
            """,
            new { userId, roleId = SystemAdminRoleId },
            cancellationToken: cancellationToken));

        return true;
    }
}
