using EliteLeads.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// <see cref="ICacheService"/> backed by ASP.NET Core's in-process <see cref="IMemoryCache"/>.
/// All public methods swallow exceptions so that cache failures never interrupt request processing.
/// </summary>
public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<MemoryCacheService> _logger;

    // Track all keys stored so we can implement prefix invalidation.
    private readonly HashSet<string> _trackedKeys = new();
    private readonly object _keyLock = new();

    public MemoryCacheService(IMemoryCache cache, ILogger<MemoryCacheService> logger)
    {
        _cache  = cache  ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            _cache.TryGetValue(key, out T? value);
            return Task.FromResult(value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache GET failed for key '{Key}'", key);
            return Task.FromResult<T?>(null);
        }
    }

    /// <inheritdoc/>
    public Task SetAsync<T>(string key, T value, TimeSpan ttl) where T : class
    {
        try
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl,
                // Evict low-priority items first under memory pressure
                Priority = CacheItemPriority.Low
            };

            _cache.Set(key, value, options);

            lock (_keyLock) { _trackedKeys.Add(key); }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache SET failed for key '{Key}'", key);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task DeleteAsync(string key)
    {
        try
        {
            _cache.Remove(key);
            lock (_keyLock) { _trackedKeys.Remove(key); }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache DELETE failed for key '{Key}'", key);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task InvalidatePrefixAsync(string prefix)
    {
        try
        {
            List<string> toRemove;
            lock (_keyLock)
            {
                toRemove = _trackedKeys
                    .Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
                    .ToList();
            }

            foreach (var key in toRemove)
            {
                _cache.Remove(key);
                lock (_keyLock) { _trackedKeys.Remove(key); }
            }

            _logger.LogDebug(
                "Cache prefix invalidation '{Prefix}': {Count} keys removed.",
                prefix, toRemove.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache prefix invalidation failed for prefix '{Prefix}'", prefix);
        }

        return Task.CompletedTask;
    }
}
