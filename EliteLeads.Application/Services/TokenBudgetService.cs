using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EliteLeads.Application.Services;

public class TokenBudgetService : ITokenBudgetService
{
    private readonly ILogger<TokenBudgetService> _logger;
    private readonly TokenBudgetSettings _settings;

    // In-memory storage for token usage logs (key = "agencyId-userId-yyyymm")
    private readonly Dictionary<string, List<TokenUsageDto>> _usageLogs = new();

    // In-memory storage for monthly budgets (key = "agencyId-userId-yyyymm")
    private readonly Dictionary<string, TokenBudgetDto> _monthlyBudgets = new();

    public TokenBudgetService(
        ILogger<TokenBudgetService> logger,
        IOptions<TokenBudgetSettings> options)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Logs a token usage event for a user/agency operation.
    /// </summary>
    public async Task LogUsageAsync(long userId, long? agencyId, TokenUsageDto usage)
    {
        if (usage == null)
            throw new ArgumentNullException(nameof(usage));

        try
        {
            usage.UserId = userId;
            usage.AgencyId = agencyId;
            usage.CreatedAt = DateTime.UtcNow;

            var currentMonth = GetCurrentYearMonth();
            var budgetKey = GetBudgetKey(agencyId, userId, currentMonth);

            // Ensure budget record exists
            if (!_monthlyBudgets.ContainsKey(budgetKey))
            {
                _monthlyBudgets[budgetKey] = new TokenBudgetDto
                {
                    AgencyId = agencyId ?? 0,
                    UserId = userId,
                    YearMonth = currentMonth,
                    AllocatedTokens = _settings.DefaultMonthlyTokens,
                    UsedTokens = 0,
                    AlertThreshold = _settings.AlertAtPercentage,
                    IsAlerted = false
                };

                _logger.LogInformation(
                    "Created new monthly budget: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}, AllocatedTokens={AllocatedTokens}",
                    userId,
                    agencyId,
                    currentMonth,
                    _settings.DefaultMonthlyTokens);
            }

            // Add usage to logs
            if (!_usageLogs.ContainsKey(budgetKey))
            {
                _usageLogs[budgetKey] = new List<TokenUsageDto>();
            }

            _usageLogs[budgetKey].Add(usage);

            // Update monthly budget
            var budget = _monthlyBudgets[budgetKey];
            var previousUsed = budget.UsedTokens;
            budget.UsedTokens += usage.TotalTokens;

            _logger.LogInformation(
                "Logged token usage: UserId={UserId}, AgencyId={AgencyId}, OperationType={OperationType}, InputTokens={InputTokens}, OutputTokens={OutputTokens}, CachedTokens={CachedTokens}, TotalTokens={TotalTokens}, PreviousUsed={PreviousUsed}, NewTotal={NewTotal}",
                userId,
                agencyId,
                usage.OperationType,
                usage.InputTokens,
                usage.OutputTokens,
                usage.CachedTokens,
                usage.TotalTokens,
                previousUsed,
                budget.UsedTokens);

            // Check if alert threshold exceeded
            var percentageUsed = (double)budget.UsedTokens / budget.AllocatedTokens * 100;
            if (percentageUsed >= budget.AlertThreshold && !budget.IsAlerted)
            {
                budget.IsAlerted = true;
                _logger.LogWarning(
                    "Token budget alert triggered: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}, UsedTokens={UsedTokens}, AllocatedTokens={AllocatedTokens}, PercentageUsed={PercentageUsed:F1}%",
                    userId,
                    agencyId,
                    currentMonth,
                    budget.UsedTokens,
                    budget.AllocatedTokens,
                    percentageUsed);
            }

            // Log if budget exceeded
            if (budget.UsedTokens > budget.AllocatedTokens)
            {
                _logger.LogError(
                    "Token budget exceeded: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}, UsedTokens={UsedTokens}, AllocatedTokens={AllocatedTokens}, ExceededBy={ExceededBy}",
                    userId,
                    agencyId,
                    currentMonth,
                    budget.UsedTokens,
                    budget.AllocatedTokens,
                    budget.UsedTokens - budget.AllocatedTokens);
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error logging token usage: UserId={UserId}, AgencyId={AgencyId}, OperationType={OperationType}",
                userId,
                agencyId,
                usage.OperationType);

            throw;
        }
    }

    /// <summary>
    /// Checks if the user/agency has remaining budget for the specified token count.
    /// Returns false if budget exceeded, without throwing exception (graceful failure).
    /// </summary>
    public async Task<bool> HasRemainingBudgetAsync(long userId, long? agencyId, int tokensNeeded = 0)
    {
        try
        {
            var budget = await GetCurrentMonthBudgetAsync(userId, agencyId);

            if (budget.RemainingTokens < tokensNeeded)
            {
                _logger.LogWarning(
                    "Insufficient token budget: UserId={UserId}, AgencyId={AgencyId}, TokensNeeded={TokensNeeded}, RemainingTokens={RemainingTokens}",
                    userId,
                    agencyId,
                    tokensNeeded,
                    budget.RemainingTokens);

                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error checking remaining budget: UserId={UserId}, AgencyId={AgencyId}, TokensNeeded={TokensNeeded}",
                userId,
                agencyId,
                tokensNeeded);

            // Graceful degradation: return false on error
            return false;
        }
    }

    /// <summary>
    /// Gets the current month's budget summary for a user/agency.
    /// </summary>
    public async Task<TokenBudgetDto> GetCurrentMonthBudgetAsync(long userId, long? agencyId)
    {
        try
        {
            var currentMonth = GetCurrentYearMonth();
            var budgetKey = GetBudgetKey(agencyId, userId, currentMonth);

            // Ensure budget record exists
            if (!_monthlyBudgets.ContainsKey(budgetKey))
            {
                _monthlyBudgets[budgetKey] = new TokenBudgetDto
                {
                    AgencyId = agencyId ?? 0,
                    UserId = userId,
                    YearMonth = currentMonth,
                    AllocatedTokens = _settings.DefaultMonthlyTokens,
                    UsedTokens = 0,
                    AlertThreshold = _settings.AlertAtPercentage,
                    IsAlerted = false
                };

                _logger.LogDebug(
                    "Created default budget: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}",
                    userId,
                    agencyId,
                    currentMonth);
            }

            var budget = _monthlyBudgets[budgetKey];

            _logger.LogDebug(
                "Retrieved budget: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}, AllocatedTokens={AllocatedTokens}, UsedTokens={UsedTokens}, RemainingTokens={RemainingTokens}",
                userId,
                agencyId,
                currentMonth,
                budget.AllocatedTokens,
                budget.UsedTokens,
                budget.RemainingTokens);

            return await Task.FromResult(budget);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error retrieving budget: UserId={UserId}, AgencyId={AgencyId}",
                userId,
                agencyId);

            throw;
        }
    }

    /// <summary>
    /// Gets the total tokens used this month by a user/agency.
    /// </summary>
    public async Task<int> GetUsedTokensThisMonthAsync(long userId, long? agencyId)
    {
        try
        {
            var budget = await GetCurrentMonthBudgetAsync(userId, agencyId);
            return budget.UsedTokens;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting used tokens: UserId={UserId}, AgencyId={AgencyId}",
                userId,
                agencyId);

            throw;
        }
    }

    /// <summary>
    /// Checks if the user/agency is near their budget limit (at or above alert threshold).
    /// </summary>
    public async Task<bool> IsNearBudgetLimitAsync(long userId, long? agencyId)
    {
        try
        {
            var budget = await GetCurrentMonthBudgetAsync(userId, agencyId);
            var percentageUsed = (double)budget.UsedTokens / budget.AllocatedTokens * 100;
            var isNear = percentageUsed >= budget.AlertThreshold;

            if (isNear)
            {
                _logger.LogWarning(
                    "Approaching budget limit: UserId={UserId}, AgencyId={AgencyId}, PercentageUsed={PercentageUsed:F1}%, Threshold={Threshold}%",
                    userId,
                    agencyId,
                    percentageUsed,
                    budget.AlertThreshold);
            }

            return isNear;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error checking budget limit: UserId={UserId}, AgencyId={AgencyId}",
                userId,
                agencyId);

            throw;
        }
    }

    /// <summary>
    /// Gets recent usage history for a user/agency.
    /// </summary>
    public async Task<List<TokenUsageDto>> GetRecentUsageAsync(long userId, long? agencyId, int days = 7)
    {
        try
        {
            var currentMonth = GetCurrentYearMonth();
            var budgetKey = GetBudgetKey(agencyId, userId, currentMonth);

            if (!_usageLogs.ContainsKey(budgetKey))
            {
                _logger.LogDebug(
                    "No usage logs found: UserId={UserId}, AgencyId={AgencyId}, YearMonth={YearMonth}",
                    userId,
                    agencyId,
                    currentMonth);

                return await Task.FromResult(new List<TokenUsageDto>());
            }

            var cutoffDate = DateTime.UtcNow.AddDays(-days);
            var recentUsage = _usageLogs[budgetKey]
                .Where(u => u.CreatedAt >= cutoffDate)
                .OrderByDescending(u => u.CreatedAt)
                .ToList();

            _logger.LogDebug(
                "Retrieved recent usage: UserId={UserId}, AgencyId={AgencyId}, Days={Days}, Count={Count}",
                userId,
                agencyId,
                days,
                recentUsage.Count);

            return await Task.FromResult(recentUsage);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting recent usage: UserId={UserId}, AgencyId={AgencyId}, Days={Days}",
                userId,
                agencyId,
                days);

            throw;
        }
    }

    /// <summary>
    /// Helper method to get current year-month in yyyymm format.
    /// </summary>
    private int GetCurrentYearMonth()
    {
        var now = DateTime.UtcNow;
        return now.Year * 100 + now.Month;
    }

    /// <summary>
    /// Helper method to generate consistent budget key for dictionary lookups.
    /// </summary>
    private string GetBudgetKey(long? agencyId, long userId, int yearMonth)
    {
        var agency = agencyId.HasValue ? agencyId.Value.ToString() : "0";
        return $"{agency}-{userId}-{yearMonth}";
    }
}
