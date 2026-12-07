using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Abstractions.Security;
using ErpAuthorization.Infrastructure.Caching;
using ErpAuthorization.Infrastructure.Outbox;
using ErpAuthorization.Infrastructure.Persistence;
using ErpAuthorization.Infrastructure.Persistence.Repositories;
using ErpAuthorization.Infrastructure.Security;
using ErpAuthorization.Infrastructure.Seeding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace ErpAuthorization.Infrastructure;

public static class DependencyInjection
{
    private const string DefaultRedisConnection = "localhost:6379,abortConnect=false";

    /// <summary>
    /// Registers SQL Server, Redis, JWT, password hashing, the outbox worker and the bootstrap seeder.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Fail fast at start-up when required secrets are missing.
        JwtOptions.LoadAndValidate(configuration);
        EnsureConnectionStringIsConfigured(configuration);

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<PermissionCacheOptions>(configuration.GetSection(PermissionCacheOptions.SectionName));
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.Configure<BootstrapAdminOptions>(configuration.GetSection(BootstrapAdminOptions.SectionName));

        AddPersistence(services);
        AddCaching(services, configuration);
        AddSecurity(services);
        AddOutbox(services);

        services.AddHostedService<BootstrapAdminSeeder>();

        return services;
    }

    /// <summary>The Redis connection string, shared by the permission cache and the SignalR backplane.</summary>
    public static string GetRedisConnectionString(this IConfiguration configuration)
    {
        return configuration.GetConnectionString("Redis") ?? DefaultRedisConnection;
    }

    /// <summary>
    /// The connection string holds a password, so it is NOT stored in appsettings.json.
    /// Development: dotnet user-secrets. Production: the ConnectionStrings__DefaultConnection environment variable.
    /// </summary>
    private static void EnsureConnectionStringIsConfigured(IConfiguration configuration)
    {
        var name = SqlConnectionFactory.ConnectionStringName;

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString(name)))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{name} is not configured. " +
                $"Development: run 'dotnet user-secrets set \"ConnectionStrings:{name}\" \"<connection string>\"' " +
                "in src/ErpAuthorization.Api. " +
                $"Production: set the environment variable ConnectionStrings__{name}.");
        }
    }

    private static void AddPersistence(IServiceCollection services)
    {
        services.AddScoped<ISqlConnectionFactory, SqlConnectionFactory>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRoleGroupRepository, RoleGroupRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IUserAssignmentRepository, UserAssignmentRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Used only inside the infrastructure layer.
        services.AddScoped<UserPermissionSnapshotRepository>();
        services.AddScoped<AbacPolicyRepository>();
    }

    private static void AddCaching(IServiceCollection services, IConfiguration configuration)
    {
        var redisConnection = configuration.GetRedisConnectionString();

        services.AddMemoryCache();
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));

        // Singleton: owns the in-memory L1 cache and the Redis invalidation subscription.
        services.AddSingleton<IUserPermissionCache, RedisUserPermissionCache>();
        services.AddScoped<IAbacPolicyProvider, CachedAbacPolicyProvider>();
    }

    private static void AddSecurity(IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
    }

    private static void AddOutbox(IServiceCollection services)
    {
        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<IOutboxSignal>(provider => provider.GetRequiredService<OutboxSignal>());
        services.AddScoped<OutboxStore>();
        services.AddHostedService<OutboxDispatcher>();
    }
}
