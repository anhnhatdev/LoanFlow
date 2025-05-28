using System.Collections.Concurrent;
using System.Text.Json;
using LoanFlow.Application.Common.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace LoanFlow.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer? _redis;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly IDatabase? _db;
    private static readonly ConcurrentDictionary<string, byte> MemoryCacheKeys = new();

    public RedisCacheService(
        IConfiguration configuration,
        IMemoryCache memoryCache,
        ILogger<RedisCacheService> logger,
        IConnectionMultiplexer? redis = null)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _redis = redis;

        try
        {
            if (_redis != null && _redis.IsConnected)
            {
                _db = _redis.GetDatabase();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis connection failed. Falling back to in-memory caching.");
        }
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_db != null && _redis != null && _redis.IsConnected)
            {
                var redisValue = await _db.StringGetAsync(key);
                if (redisValue.HasValue)
                {
                    return JsonSerializer.Deserialize<T>(redisValue.ToString());
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve key {Key} from Redis. Checking memory cache fallback.", key);
        }

        if (_memoryCache.TryGetValue(key, out T? cachedInMemory))
        {
            return cachedInMemory;
        }

        return default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        var defaultExpiry = expiry ?? TimeSpan.FromMinutes(10);
        var json = JsonSerializer.Serialize(value);

        try
        {
            if (_db != null && _redis != null && _redis.IsConnected)
            {
                await _db.StringSetAsync(key, json, defaultExpiry);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist key {Key} to Redis. Storing in memory cache fallback.", key);
        }

        _memoryCache.Set(key, value, defaultExpiry);
        MemoryCacheKeys.TryAdd(key, 0);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_db != null && _redis != null && _redis.IsConnected)
            {
                await _db.KeyDeleteAsync(key);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete key {Key} from Redis.", key);
        }

        _memoryCache.Remove(key);
        MemoryCacheKeys.TryRemove(key, out _);
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_redis != null && _redis.IsConnected)
            {
                var endpoints = _redis.GetEndPoints();
                foreach (var endpoint in endpoints)
                {
                    var server = _redis.GetServer(endpoint);
                    var keys = server.Keys(pattern: $"{prefix}*").ToArray();
                    if (keys.Length > 0 && _db != null)
                    {
                        await _db.KeyDeleteAsync(keys);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to remove keys by prefix {Prefix} from Redis.", prefix);
        }

        var matchingKeys = MemoryCacheKeys.Keys.Where(k => k.StartsWith(prefix)).ToList();
        foreach (var key in matchingKeys)
        {
            _memoryCache.Remove(key);
            MemoryCacheKeys.TryRemove(key, out _);
        }
    }
}
