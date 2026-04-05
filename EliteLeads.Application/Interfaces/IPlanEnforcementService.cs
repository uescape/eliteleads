namespace EliteLeads.Application.Interfaces;

public interface IPlanEnforcementService
{
    /// <summary>
    /// Throws QuotaExceededException if the user has hit their lead acquisition quota.
    /// No-ops if the user is SuperAdmin or has unlimited quota.
    /// </summary>
    Task CheckLeadQuotaAsync(long userId);

    /// <summary>
    /// Throws FeatureNotAvailableException if the feature is not in the user's plan.
    /// No-ops if the user is SuperAdmin.
    /// feature: use PlanFeature.* constants.
    /// </summary>
    Task CheckFeatureAsync(long userId, string feature);

    /// <summary>
    /// Increments LeadQuotaUsed by 1 for the user.
    /// </summary>
    Task IncrementQuotaAsync(long userId);

    /// <summary>
    /// Resets LeadQuotaUsed to 0 for all users whose effective plan has QuotaResetType = "Monthly".
    /// Called by the monthly background service.
    /// </summary>
    Task ResetMonthlyQuotasAsync();
}
