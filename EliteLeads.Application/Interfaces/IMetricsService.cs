namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Lightweight in-process metrics sink.
/// All methods are fire-and-forget; implementations must never throw.
/// </summary>
public interface IMetricsService
{
    /// <summary>Records that a request completed in <paramref name="elapsedMs"/> milliseconds.</summary>
    void RecordRequestDuration(string endpoint, int statusCode, long elapsedMs);

    /// <summary>Increments the cache hit counter for <paramref name="cacheKey"/>.</summary>
    void RecordCacheHit(string cacheKey);

    /// <summary>Increments the cache miss counter for <paramref name="cacheKey"/>.</summary>
    void RecordCacheMiss(string cacheKey);

    /// <summary>Records a webhook delivery outcome.</summary>
    void RecordWebhookDelivery(bool success);

    /// <summary>Writes a snapshot of accumulated metrics to the application log.</summary>
    void DumpMetrics();
}
