using System.Collections.Concurrent;
using System.Text.Json;
using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Domain.Authorization;
using ErpAuthorization.Domain.Users;
using ErpAuthorization.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace ErpAuthorization.Infrastructure.Caching;

/// <summary>
/// Two-level permission cache. In the default "Fast" mode a permission-protected request touches NO database.
/// <code>
///   L1  in-process memory (seconds)   ~0 cost, no serialization
///   L2  Redis (minutes)               shared by all API servers
///   DB  only on a double miss         single-flight per user
/// </code>
/// Freshness is event driven, not polled: every change writes an outbox row in the same SQL transaction,
/// the outbox worker calls <see cref="RemoveAsync"/>, which deletes the Redis key and publishes on a Redis
/// channel so EVERY server drops its L1 copy. The TTLs are only a safety net (e.g. tables edited by hand).
/// <para>
/// Mode "Strict" keeps one cheap query per request (IsActive + SecurityVersion) for deployments that cannot
/// tolerate even milliseconds of staleness.
/// </para>
/// </summary>
/// <remarks>Registered as a singleton: it owns the L1 cache and the Redis subscription.</remarks>
internal sealed class RedisUserPermissionCache : IUserPermissionCache
{
    private static readonly RedisChannel InvalidationChannel = RedisChannel.Literal("erp:authz:invalidate");
    private static readonly TimeSpan InactiveLocalTimeToLive = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan InactiveRedisTimeToLive = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan EpochTimeToLive = TimeSpan.FromDays(1);

    private readonly IDatabase _redis;
    private readonly ISubscriber _subscriber;
    private readonly IMemoryCache _localCache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RedisUserPermissionCache> _logger;
    private readonly PermissionCacheOptions _options;

    /// <summary>In-flight database loads, so concurrent requests for the same cold user share ONE query.</summary>
    private readonly ConcurrentDictionary<Guid, Lazy<Task<UserPermissionSnapshot>>> _loadsInFlight = new();

    /// <summary>
    /// Bumped on every invalidation. Stops a slow in-flight load from putting data that is older than the
    /// invalidation back into L1.
    /// </summary>
    private readonly ConcurrentDictionary<Guid, int> _generations = new();

    public RedisUserPermissionCache(
        IConnectionMultiplexer redis,
        IMemoryCache localCache,
        IServiceScopeFactory scopeFactory,
        IOptions<PermissionCacheOptions> options,
        ILogger<RedisUserPermissionCache> logger)
    {
        _redis = redis.GetDatabase();
        _subscriber = redis.GetSubscriber();
        _localCache = localCache;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;

        SubscribeToInvalidations();
    }

    private TimeSpan LocalTimeToLive => TimeSpan.FromSeconds(_options.LocalSeconds);

    private TimeSpan RedisTimeToLive => TimeSpan.FromMinutes(_options.RedisMinutes);

    public async Task<UserPermissionSnapshot?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (_options.IsStrict)
        {
            return await GetStrictAsync(userId, cancellationToken);
        }

        if (_localCache.TryGetValue(LocalKey(userId), out UserPermissionSnapshot? cached) && cached is not null)
        {
            return cached;
        }

        var generationBeforeLoad = _generations.GetValueOrDefault(userId);

        var snapshot = await ReadFromRedisAsync(userId) ?? await LoadOnceAsync(userId, cancellationToken);

        var wasInvalidatedMeanwhile = _generations.GetValueOrDefault(userId) != generationBeforeLoad;

        if (!wasInvalidatedMeanwhile)
        {
            var timeToLive = snapshot.IsActive ? LocalTimeToLive : InactiveLocalTimeToLive;
            _localCache.Set(LocalKey(userId), snapshot, timeToLive);
        }

        return snapshot;
    }

    public async Task RemoveAsync(Guid userId, CancellationToken cancellationToken)
    {
        EvictLocal(userId);

        // Bumping the epoch makes any concurrent slow load refuse to write its stale result to Redis.
        var epochKey = EpochKey(userId);
        await _redis.StringIncrementAsync(epochKey);
        await _redis.KeyExpireAsync(epochKey, EpochTimeToLive);

        await _redis.KeyDeleteAsync(SnapshotKey(userId));

        // Every server (including this one) drops its L1 copy.
        await _subscriber.PublishAsync(InvalidationChannel, userId.ToString("N"));
    }

    // ---- Private ---------------------------------------------------------------------------------

    private static string SnapshotKey(Guid userId) => $"erp:authz:user:{userId:N}";

    private static string EpochKey(Guid userId) => $"erp:authz:epoch:{userId:N}";

    private static string LocalKey(Guid userId) => $"authz:{userId:N}";

    private void SubscribeToInvalidations()
    {
        try
        {
            _subscriber.Subscribe(InvalidationChannel, (_, message) =>
            {
                if (Guid.TryParse(message.ToString(), out var userId))
                {
                    EvictLocal(userId);
                }
            });
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Could not subscribe to the permission invalidation channel; L1 relies on its short TTL.");
        }
    }

    private async Task<UserPermissionSnapshot?> GetStrictAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserSecurityState? state;

        using (var scope = _scopeFactory.CreateScope())
        {
            // The single, cheap query per request.
            var repository = scope.ServiceProvider.GetRequiredService<UserPermissionSnapshotRepository>();
            state = await repository.GetSecurityStateAsync(userId, cancellationToken);
        }

        if (state is null)
        {
            return UserPermissionSnapshot.Empty(userId);
        }

        var cached = await ReadFromRedisAsync(userId);

        var cachedIsCurrent =
            cached is not null &&
            cached.IsActive == state.IsActive &&
            cached.SecurityVersion == state.SecurityVersion;

        return cachedIsCurrent ? cached : await LoadOnceAsync(userId, cancellationToken);
    }

    private void EvictLocal(Guid userId)
    {
        _generations.AddOrUpdate(userId, 1, (_, generation) => generation + 1);
        _localCache.Remove(LocalKey(userId));
    }

    private async Task<UserPermissionSnapshot?> ReadFromRedisAsync(Guid userId)
    {
        try
        {
            var json = await _redis.StringGetAsync(SnapshotKey(userId));

            if (!json.HasValue)
            {
                return null;
            }

            return JsonSerializer.Deserialize<UserPermissionSnapshot>((string)json!)?.Normalize();
        }
        catch (Exception exception)
        {
            // A Redis outage must not take the API down: fall back to the database.
            _logger.LogWarning(exception, "Redis read failed for {UserId}; falling back to the database.", userId);
            return null;
        }
    }

    /// <summary>Many concurrent requests for the same cold user trigger ONE database load.</summary>
    private async Task<UserPermissionSnapshot> LoadOnceAsync(Guid userId, CancellationToken cancellationToken)
    {
        var load = _loadsInFlight.GetOrAdd(
            userId,
            id => new Lazy<Task<UserPermissionSnapshot>>(() => LoadAndStoreAsync(id)));

        try
        {
            return await load.Value.WaitAsync(cancellationToken);
        }
        finally
        {
            _loadsInFlight.TryRemove(new KeyValuePair<Guid, Lazy<Task<UserPermissionSnapshot>>>(userId, load));
        }
    }

    private async Task<UserPermissionSnapshot> LoadAndStoreAsync(Guid userId)
    {
        var epochKey = EpochKey(userId);
        var epochBeforeLoad = RedisValue.Null;

        try
        {
            epochBeforeLoad = await _redis.StringGetAsync(epochKey);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Redis epoch read failed for {UserId}", userId);
        }

        UserPermissionSnapshot snapshot;

        using (var scope = _scopeFactory.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<UserPermissionSnapshotRepository>();
            snapshot = (await repository.LoadAsync(userId, CancellationToken.None)).Normalize();
        }

        try
        {
            // Compare-and-set: write only if NO invalidation happened since the load started.
            var transaction = _redis.CreateTransaction();

            transaction.AddCondition(epochBeforeLoad.HasValue
                ? Condition.StringEqual(epochKey, epochBeforeLoad)
                : Condition.KeyNotExists(epochKey));

            var timeToLive = snapshot.IsActive ? RedisTimeToLive : InactiveRedisTimeToLive;
            _ = transaction.StringSetAsync(SnapshotKey(userId), JsonSerializer.Serialize(snapshot), timeToLive);

            await transaction.ExecuteAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Redis write failed for {UserId}", userId);
        }

        return snapshot;
    }
}
