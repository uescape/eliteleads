namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Abstraction over an in-process or distributed cache.
/// Implementations must be thread-safe and must not throw on cache miss or
/// transient infrastructure failures — callers should always fall back to
/// the database when this returns null.
/// </summary>
public interface ICacheService
{
    /// <summary>Returns the cached value or <c>default</c> if not found.</summary>
    Task<T?> GetAsync<T>(string key) where T : class;

    /// <summary>Stores a value with the given TTL.</summary>
    Task SetAsync<T>(string key, T value, TimeSpan ttl) where T : class;

    /// <summary>Removes a single key.</summary>
    Task DeleteAsync(string key);

    /// <summary>
    /// Removes all keys whose string representation starts with <paramref name="prefix"/>.
    /// Useful for invalidating an agency's entire cached data set.
    /// </summary>
    Task InvalidatePrefixAsync(string prefix);
}
