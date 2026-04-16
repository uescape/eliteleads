using EliteLeads.Application.DTOs;

namespace EliteLeads.Application.Interfaces;

public interface ITokenBudgetService
{
    /// <summary>
    /// Logs a token usage event for a user/agency operation.
    /// </summary>
    /// <param name="userId">The user who performed the operation</param>
    /// <param name="agencyId">Optional agency ID (for multi-tenant scenarios)</param>
    /// <param name="usage">Token usage details including operation type and token counts</param>
    Task LogUsageAsync(long userId, long? agencyId, TokenUsageDto usage);

    /// <summary>
    /// Checks if the user/agency has remaining budget for the specified token count.
    /// </summary>
    /// <param name="userId">The user to check budget for</param>
    /// <param name="agencyId">Optional agency ID</param>
    /// <param name="tokensNeeded">Number of tokens needed (default 0 checks remaining > 0)</param>
    /// <returns>True if sufficient budget remains, false otherwise</returns>
    Task<bool> HasRemainingBudgetAsync(long userId, long? agencyId, int tokensNeeded = 0);

    /// <summary>
    /// Gets the current month's budget summary for a user/agency.
    /// </summary>
    /// <param name="userId">The user to get budget for</param>
    /// <param name="agencyId">Optional agency ID</param>
    /// <returns>Budget DTO with allocated, used, and remaining tokens</returns>
    Task<TokenBudgetDto> GetCurrentMonthBudgetAsync(long userId, long? agencyId);

    /// <summary>
    /// Gets the total tokens used this month by a user/agency.
    /// </summary>
    /// <param name="userId">The user to check usage for</param>
    /// <param name="agencyId">Optional agency ID</param>
    /// <returns>Total tokens used in the current month</returns>
    Task<int> GetUsedTokensThisMonthAsync(long userId, long? agencyId);

    /// <summary>
    /// Checks if the user/agency is near their budget limit (at or above alert threshold).
    /// </summary>
    /// <param name="userId">The user to check</param>
    /// <param name="agencyId">Optional agency ID</param>
    /// <returns>True if at or above alert threshold, false otherwise</returns>
    Task<bool> IsNearBudgetLimitAsync(long userId, long? agencyId);

    /// <summary>
    /// Gets recent usage history for a user/agency.
    /// </summary>
    /// <param name="userId">The user to get usage for</param>
    /// <param name="agencyId">Optional agency ID</param>
    /// <param name="days">Number of past days to include (default 7)</param>
    /// <returns>List of recent token usage records</returns>
    Task<List<TokenUsageDto>> GetRecentUsageAsync(long userId, long? agencyId, int days = 7);
}
