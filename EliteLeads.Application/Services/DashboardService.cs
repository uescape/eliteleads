using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly EliteLeadsDbContext _context;

    public DashboardService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<DashboardDto>> GetDashboardAsync(long? agencyId)
    {
        // Users with no agency get an empty dashboard
        if (agencyId == null)
        {
            return ApiResponse<DashboardDto>.Ok(new DashboardDto());
        }

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var leadsBase = _context.Leads.Where(l => l.IsDeleted != true && l.AgencyId == agencyId);

        var totalLeads = await leadsBase.CountAsync();
        // Companies don't have AgencyId — count via leads that belong to this agency
        var totalCompanies = await _context.Leads
            .Where(l => l.IsDeleted != true && l.AgencyId == agencyId && l.CompanyId != null)
            .Select(l => l.CompanyId)
            .Distinct()
            .CountAsync();
        var totalUsers = await _context.Users.CountAsync(u => u.IsActive == true && u.AgencyId == agencyId);
        var newLeadsThisMonth = await leadsBase.CountAsync(l => l.CreatedAt >= monthStart);

        var leadsByStatus = await leadsBase
            .Where(l => l.Status != null)
            .GroupBy(l => l.Status!.DisplayText)
            .Select(g => new StatusCountDto { StatusName = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var leadsBySource = await leadsBase
            .Where(l => l.Source != null)
            .GroupBy(l => l.Source!.DisplayText)
            .Select(g => new SourceCountDto { SourceName = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var recentLeads = await leadsBase
            .Include(l => l.Company)
            .Include(l => l.Status)
            .OrderByDescending(l => l.CreatedAt)
            .Take(10)
            .Select(l => new RecentLeadDto
            {
                LeadId = l.LeadId,
                FullName = (l.FirstName ?? "") + " " + (l.LastName ?? ""),
                CompanyName = l.Company != null ? l.Company.CompanyName : null,
                StatusName = l.Status != null ? l.Status.DisplayText : null,
                CreatedAt = l.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync();

        var dashboard = new DashboardDto
        {
            TotalLeads = totalLeads,
            TotalCompanies = totalCompanies,
            TotalUsers = totalUsers,
            NewLeadsThisMonth = newLeadsThisMonth,
            LeadsByStatus = leadsByStatus,
            LeadsBySource = leadsBySource,
            RecentLeads = recentLeads
        };

        return ApiResponse<DashboardDto>.Ok(dashboard);
    }
}
