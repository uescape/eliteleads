using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class PlanResolverService : IPlanResolverService
{
    private readonly EliteLeadsDbContext _context;

    // Per-request cache (this service is registered as Scoped)
    private long _cachedUserId = -1;
    private SubscriptionPlan? _cachedPlan;

    public PlanResolverService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<SubscriptionPlan?> ResolveAsync(long userId)
    {
        if (_cachedUserId == userId)
            return _cachedPlan;

        var user = await _context.Users
            .Include(u => u.Agency)
                .ThenInclude(a => a!.SubscriptionPlan)
            .Include(u => u.SubscriptionPlan)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            _cachedUserId = userId;
            _cachedPlan = null;
            return null;
        }

        // Agency members inherit the agency's plan
        if (user.AgencyId != null && user.Agency?.SubscriptionPlan != null)
        {
            _cachedUserId = userId;
            _cachedPlan = user.Agency.SubscriptionPlan;
            return _cachedPlan;
        }

        // Solo user uses their own plan
        _cachedUserId = userId;
        _cachedPlan = user.SubscriptionPlan;
        return _cachedPlan;
    }
}
