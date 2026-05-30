using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly EliteLeadsDbContext _context;

    public AdminController(EliteLeadsDbContext context)
    {
        _context = context;
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(claim, out var id) ? id : 0;
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] string? search,
        [FromQuery] string? entityType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return Unauthorized(new { success = false, message = "User not found." });

        pageSize = Math.Min(pageSize, 100);
        page = Math.Max(page, 1);

        var query = _context.AuditLogs
            .AsNoTracking()
            .Include(l => l.User)
            .Where(l => !user.AgencyId.HasValue || l.AgencyId == user.AgencyId);

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(l => l.EntityType == entityType);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(l =>
                (l.Action != null && l.Action.ToLower().Contains(s)) ||
                (l.Details != null && l.Details.ToLower().Contains(s)) ||
                (l.EntityType != null && l.EntityType.ToLower().Contains(s)));
        }

        var totalCount = await query.CountAsync();
        var rawItems = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rawItems.Select(l => new AuditLogDto
        {
            LogId = l.LogId,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            Action = l.Action,
            Details = l.Details,
            PerformedByName = l.User?.UserName,
            IpAddress = l.IpAddress,
            CreatedAt = l.CreatedAt.ToString("O")
        }).ToList();

        return Ok(new
        {
            success = true,
            data = new AuditLogsPagedDto
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            },
            message = ""
        });
    }
}
