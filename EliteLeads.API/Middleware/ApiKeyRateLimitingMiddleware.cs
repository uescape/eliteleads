using System.Collections.Concurrent;
using System.Net;

namespace EliteLeads.API.Middleware;

/// <summary>
/// Sliding-window rate limiter for API key requests.
/// Limits: 100 requests per minute per API key.
/// The API key is read from the <c>X-Api-Key</c> request header.
/// JWT-authenticated requests (no X-Api-Key header) are not rate-limited here.
/// </summary>
public class ApiKeyRateLimitingMiddleware
{
    private const int MaxRequestsPerMinute = 100;

    // Key: apiKey value → sorted set of UTC ticks for requests in the current window
    private static readonly ConcurrentDictionary<string, SlidingWindow> Windows = new();

    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyRateLimitingMiddleware> _logger;

    public ApiKeyRateLimitingMiddleware(
        RequestDelegate next,
        ILogger<ApiKeyRateLimitingMiddleware> logger)
    {
        _next   = next   ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only rate-limit API key requests
        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
        {
            await _next(context);
            return;
        }

        // Skip health check
        if (context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var apiKey = apiKeyHeader.ToString();
        var window = Windows.GetOrAdd(apiKey, _ => new SlidingWindow());

        var now = DateTime.UtcNow;
        var (count, remaining) = window.RecordRequest(now, MaxRequestsPerMinute);

        context.Response.Headers["X-RateLimit-Limit"]     = MaxRequestsPerMinute.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = Math.Max(0, remaining).ToString();
        context.Response.Headers["X-RateLimit-Window"]    = "60";

        if (count > MaxRequestsPerMinute)
        {
            _logger.LogWarning(
                "Rate limit exceeded for API key '{KeyPrefix}...' at {Path}",
                apiKey.Length > 8 ? apiKey[..8] : apiKey,
                context.Request.Path);

            context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                """{"success":false,"data":null,"message":"Rate limit exceeded. Max 100 requests per minute."}""");
            return;
        }

        await _next(context);
    }
}

/// <summary>
/// Thread-safe 60-second sliding window counter.
/// </summary>
internal sealed class SlidingWindow
{
    private readonly Queue<long> _timestamps = new();
    private readonly object _lock = new();

    /// <summary>
    /// Records a request timestamp and returns (current count, remaining slots).
    /// </summary>
    public (int Count, int Remaining) RecordRequest(DateTime utcNow, int limit)
    {
        var windowStart = utcNow.AddSeconds(-60).Ticks;
        var nowTicks    = utcNow.Ticks;

        lock (_lock)
        {
            // Evict timestamps outside the window
            while (_timestamps.Count > 0 && _timestamps.Peek() < windowStart)
                _timestamps.Dequeue();

            _timestamps.Enqueue(nowTicks);
            var count = _timestamps.Count;
            return (count, limit - count);
        }
    }
}
