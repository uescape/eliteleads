using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

public interface IPlanResolverService
{
    /// <summary>
    /// Returns the effective SubscriptionPlan for a user.
    /// If the user belongs to an agency, returns the agency's plan.
    /// If the user has their own plan, returns that.
    /// Returns null if neither is set (treated as no plan / most restrictive).
    /// Result is cached for the lifetime of the request (scoped service).
    /// </summary>
    Task<SubscriptionPlan?> ResolveAsync(long userId);
}
