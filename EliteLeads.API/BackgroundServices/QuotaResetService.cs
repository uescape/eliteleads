using EliteLeads.Application.Interfaces;

namespace EliteLeads.API.BackgroundServices;

public class QuotaResetService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<QuotaResetService> _logger;

    public QuotaResetService(IServiceScopeFactory scopeFactory, ILogger<QuotaResetService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("QuotaResetService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = GetDelayUntilNextMonthlyReset();
            _logger.LogInformation("QuotaResetService: next reset in {Delay}", delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (stoppingToken.IsCancellationRequested)
                break;

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var enforcement = scope.ServiceProvider.GetRequiredService<IPlanEnforcementService>();
                await enforcement.ResetMonthlyQuotasAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "QuotaResetService: error during monthly reset.");
            }
        }

        _logger.LogInformation("QuotaResetService stopped.");
    }

    /// <summary>
    /// Returns the TimeSpan until 00:00 UTC on the 1st of the next month.
    /// </summary>
    private static TimeSpan GetDelayUntilNextMonthlyReset()
    {
        var now = DateTime.UtcNow;
        var nextReset = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        return nextReset - now;
    }
}
