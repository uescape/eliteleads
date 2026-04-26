using System.Diagnostics;
using EliteLeads.Application.Interfaces;

namespace EliteLeads.API.Middleware;

/// <summary>
/// Measures wall-clock time for each HTTP request and records it via
/// <see cref="IMetricsService"/>. Also adds an <c>X-Response-Time-Ms</c> header.
/// </summary>
public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestTimingMiddleware(RequestDelegate next)
        => _next = next ?? throw new ArgumentNullException(nameof(next));

    public async Task InvokeAsync(HttpContext context, IMetricsService metrics)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            var elapsedMs = sw.ElapsedMilliseconds;
            var endpoint  = context.Request.Path.Value ?? "/";
            var status    = context.Response.StatusCode;

            metrics.RecordRequestDuration(endpoint, status, elapsedMs);

            // Add timing header if headers haven't been sent yet
            if (!context.Response.HasStarted)
                context.Response.Headers["X-Response-Time-Ms"] = elapsedMs.ToString();
        }
    }
}
