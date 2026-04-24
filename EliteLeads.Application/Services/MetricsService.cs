using System.Collections.Concurrent;
using EliteLeads.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Lightweight in-process metrics accumulator.
/// Metrics are logged on a periodic basis and are never persisted across restarts.
/// This is intentionally simple — replace with Application Insights or Prometheus in production.
/// </summary>
public class MetricsService : IMetricsService
{
    private readonly ILogger<MetricsService> _logger;

    // Thread-safe counters
    private long _totalRequests;
    private long _totalRequestMs;
    private long _cacheHits;
    private long _cacheMisses;
    private long _webhookSuccesses;
    private long _webhookFailures;

    // Per-endpoint latency tracking (endpoint → [count, totalMs])
    private readonly ConcurrentDictionary<string, (long Count, long TotalMs)> _endpoints = new();

    public MetricsService(ILogger<MetricsService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public void RecordRequestDuration(string endpoint, int statusCode, long elapsedMs)
    {
        Interlocked.Increment(ref _totalRequests);
        Interlocked.Add(ref _totalRequestMs, elapsedMs);

        _endpoints.AddOrUpdate(
            $"{statusCode}:{endpoint}",
            (1, elapsedMs),
            (_, existing) => (existing.Count + 1, existing.TotalMs + elapsedMs));
    }

    /// <inheritdoc/>
    public void RecordCacheHit(string cacheKey)
        => Interlocked.Increment(ref _cacheHits);

    /// <inheritdoc/>
    public void RecordCacheMiss(string cacheKey)
        => Interlocked.Increment(ref _cacheMisses);

    /// <inheritdoc/>
    public void RecordWebhookDelivery(bool success)
    {
        if (success)
            Interlocked.Increment(ref _webhookSuccesses);
        else
            Interlocked.Increment(ref _webhookFailures);
    }

    /// <inheritdoc/>
    public void DumpMetrics()
    {
        var totalReqs = Interlocked.Read(ref _totalRequests);
        var totalMs   = Interlocked.Read(ref _totalRequestMs);
        var cHits     = Interlocked.Read(ref _cacheHits);
        var cMisses   = Interlocked.Read(ref _cacheMisses);
        var wOk       = Interlocked.Read(ref _webhookSuccesses);
        var wFail     = Interlocked.Read(ref _webhookFailures);

        var avgMs = totalReqs > 0 ? totalMs / (double)totalReqs : 0;
        var hitRate = (cHits + cMisses) > 0
            ? (cHits * 100.0 / (cHits + cMisses))
            : 0;

        _logger.LogInformation(
            "=== EliteLeads Metrics Snapshot === " +
            "Requests: {Reqs} | Avg Latency: {AvgMs:F1}ms | " +
            "Cache hit rate: {HitRate:F1}% ({Hits} hits / {Misses} misses) | " +
            "Webhooks: {WOk} ok / {WFail} failed",
            totalReqs, avgMs, hitRate, cHits, cMisses, wOk, wFail);

        // Log top 5 slowest endpoints
        var topSlow = _endpoints
            .Select(kv => new
            {
                Key    = kv.Key,
                Count  = kv.Value.Count,
                AvgMs  = kv.Value.TotalMs / (double)kv.Value.Count
            })
            .OrderByDescending(x => x.AvgMs)
            .Take(5);

        foreach (var ep in topSlow)
        {
            _logger.LogInformation(
                "  Endpoint {Key}: {Count} req, avg {AvgMs:F1}ms",
                ep.Key, ep.Count, ep.AvgMs);
        }
    }
}
