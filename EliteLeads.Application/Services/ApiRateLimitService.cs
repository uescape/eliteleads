namespace EliteLeads.Application.Services;

using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using EliteLeads.Application.DTOs;
using Microsoft.EntityFrameworkCore;

public class ApiRateLimitService : IApiRateLimitService
{
    private readonly EliteLeadsDbContext _context;
    private const int DefaultDailyLimit = 10;
    private const int DefaultWeeklyLimit = 50;
    private const int DefaultMonthlyLimit = 200;

    public ApiRateLimitService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<(bool CanFetch, string Message)> CanFetchAsync(long? agencyId, long connectorId)
    {
        var config = await _context.Set<FetchRateLimitConfig>()
            .FirstOrDefaultAsync(c => c.AgencyId == agencyId)
            ?? new FetchRateLimitConfig
            {
                FetchesPerDay = DefaultDailyLimit,
                FetchesPerWeek = DefaultWeeklyLimit,
                FetchesPerMonth = DefaultMonthlyLimit
            };

        var now = DateTime.UtcNow;
        var today = now.Date;
        // Calculate week start (Monday 00:00 UTC)
        var daysToMonday = (int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1;
        var weekStart = today.AddDays(-daysToMonday);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var dailyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= today)
            .CountAsync();

        var weeklyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= weekStart)
            .CountAsync();

        var monthlyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= monthStart)
            .CountAsync();

        if (config.FetchesPerDay > 0 && dailyUsed >= config.FetchesPerDay)
            return (false, $"Daily limit reached ({dailyUsed} of {config.FetchesPerDay} used). Resets tomorrow.");

        if (config.FetchesPerWeek > 0 && weeklyUsed >= config.FetchesPerWeek)
        {
            var nextMonday = weekStart.AddDays(7);
            return (false, $"Weekly limit reached ({weeklyUsed} of {config.FetchesPerWeek} used). Resets {nextMonday:MMM d}.");
        }

        if (config.FetchesPerMonth > 0 && monthlyUsed >= config.FetchesPerMonth)
        {
            var nextMonth = monthStart.AddMonths(1);
            return (false, $"Monthly limit reached ({monthlyUsed} of {config.FetchesPerMonth} used). Resets {nextMonth:MMM 1}.");
        }

        return (true, "");
    }

    public async Task IncrementFetchCountAsync(long? agencyId, long connectorId, long userId, int recordCount)
    {
        var log = new FetchLog
        {
            AgencyId = agencyId,
            ConnectorId = connectorId,
            UserId = userId,
            RecordsFetched = recordCount,
            Success = true,
            FetchedAt = DateTime.UtcNow
        };

        _context.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<FetchQuotaDto> GetRemainingQuotaAsync(long? agencyId, long connectorId)
    {
        var config = await _context.Set<FetchRateLimitConfig>()
            .FirstOrDefaultAsync(c => c.AgencyId == agencyId)
            ?? new FetchRateLimitConfig
            {
                FetchesPerDay = DefaultDailyLimit,
                FetchesPerWeek = DefaultWeeklyLimit,
                FetchesPerMonth = DefaultMonthlyLimit
            };

        var now = DateTime.UtcNow;
        var today = now.Date;
        // Calculate week start (Monday 00:00 UTC)
        var daysToMonday = (int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1;
        var weekStart = today.AddDays(-daysToMonday);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var dailyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= today)
            .CountAsync();

        var weeklyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= weekStart)
            .CountAsync();

        var monthlyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= monthStart)
            .CountAsync();

        return new FetchQuotaDto
        {
            DailyUsed = dailyUsed,
            DailyLimit = config.FetchesPerDay,
            WeeklyUsed = weeklyUsed,
            WeeklyLimit = config.FetchesPerWeek,
            MonthlyUsed = monthlyUsed,
            MonthlyLimit = config.FetchesPerMonth,
            CanFetch = (config.FetchesPerDay == 0 || dailyUsed < config.FetchesPerDay) &&
                       (config.FetchesPerWeek == 0 || weeklyUsed < config.FetchesPerWeek) &&
                       (config.FetchesPerMonth == 0 || monthlyUsed < config.FetchesPerMonth),
            NextResetDay = weekStart.AddDays(7).ToString("MMM d")
        };
    }

    public async Task<PagedResult<FetchLogDto>> GetFetchHistoryAsync(long? agencyId, int page, int pageSize)
    {
        var query = _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId)
            .OrderByDescending(l => l.FetchedAt);

        var totalCount = await query.CountAsync();
        var logs = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new FetchLogDto
            {
                LogId = l.LogId,
                ConnectorName = l.Connector.Name,
                RecordsFetched = l.RecordsFetched,
                Success = l.Success,
                ErrorMessage = l.ErrorMessage,
                FetchedAt = l.FetchedAt
            })
            .ToListAsync();

        return new PagedResult<FetchLogDto>
        {
            Items = logs,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
