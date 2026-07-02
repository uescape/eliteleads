using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/agencies")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class AgenciesController : ControllerBase
{
    private readonly EliteLeadsDbContext _context;
    private readonly IUserService _userService;

    public AgenciesController(EliteLeadsDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(claim, out var id) ? id : 0;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyAgency()
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user?.AgencyId == null)
            return NotFound(new { success = false, message = "No agency associated with this account." });

        var agency = await _context.Agencies
            .Include(a => a.SubscriptionPlan)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AgencyId == user.AgencyId.Value);

        if (agency == null)
            return NotFound(new { success = false, message = "Agency not found." });

        var memberCount = await _context.Users.CountAsync(u => u.AgencyId == agency.AgencyId && u.IsActive == true);
        var maxUsers = agency.SubscriptionPlan?.MaxUsers ?? agency.MaxUsers;

        var dto = new AgencySettingsDto
        {
            AgencyId = agency.AgencyId,
            AgencyName = agency.AgencyName,
            SubscriptionStatus = agency.SubscriptionStatus,
            PlanName = agency.SubscriptionPlan?.PlanName,
            TotalMembers = memberCount,
            MaxUsers = maxUsers
        };

        return Ok(new { success = true, data = dto, message = "" });
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyAgency([FromBody] UpdateAgencySettingsDto dto)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user?.AgencyId == null)
            return NotFound(new { success = false, message = "No agency associated with this account." });

        var agency = await _context.Agencies.FindAsync(user.AgencyId.Value);
        if (agency == null)
            return NotFound(new { success = false, message = "Agency not found." });

        if (!string.IsNullOrWhiteSpace(dto.AgencyName))
        {
            agency.AgencyName = dto.AgencyName.Trim();
            agency.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return Ok(new { success = true, message = "Agency settings updated." });
    }

    [HttpGet("members")]
    public async Task<IActionResult> GetMembers()
    {
        var userId = GetCurrentUserId();
        var caller = await _context.Users.FindAsync(userId);
        if (caller?.AgencyId == null)
            return NotFound(new { success = false, message = "No agency associated with this account." });

        var result = await _userService.GetAllUsersAsync(caller.AgencyId.Value);
        return Ok(result);
    }

    [HttpPost("members")]
    public async Task<IActionResult> AddMember([FromBody] AddAgencyMemberDto dto)
    {
        var userId = GetCurrentUserId();
        var caller = await _context.Users.FindAsync(userId);
        if (caller?.AgencyId == null)
            return NotFound(new { success = false, message = "No agency associated with this account." });

        var createDto = new CreateUserDto
        {
            FullName = dto.FullName,
            Email = dto.Email,
            Password = dto.Password,
            Role = dto.Role,
            AgencyId = caller.AgencyId.Value
        };

        var result = await _userService.CreateUserAsync(createDto);
        if (!result.Success)
            return BadRequest(new { success = false, message = result.Message });

        return Ok(new { success = true, data = result.Data, message = "Member added." });
    }

    [HttpPatch("members/{memberId:long}/status")]
    public async Task<IActionResult> ToggleMemberStatus(long memberId, [FromBody] ToggleMemberStatusDto dto)
    {
        var userId = GetCurrentUserId();
        var caller = await _context.Users.FindAsync(userId);
        if (caller?.AgencyId == null)
            return NotFound(new { success = false, message = "No agency associated with this account." });

        var member = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == memberId && u.AgencyId == caller.AgencyId.Value);
        if (member == null)
            return NotFound(new { success = false, message = "Member not found in your agency." });

        var updateDto = new UpdateUserDto { IsActive = dto.IsActive };
        var result = await _userService.UpdateUserAsync(memberId, updateDto);
        if (!result.Success)
            return BadRequest(new { success = false, message = result.Message });

        return Ok(new { success = true, message = dto.IsActive ? "Member activated." : "Member deactivated." });
    }

    [HttpGet("commissions/summary")]
    public async Task<IActionResult> GetCommissionSummary()
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return Unauthorized(new { success = false, message = "User not found." });

        var query = _context.LeadCreditTransactions.AsNoTracking();
        query = user.AgencyId.HasValue
            ? query.Where(t => t.AgencyId == user.AgencyId)
            : query.Where(t => t.UserId == userId);

        var transactions = await query.ToListAsync();

        var summary = new CommissionSummaryDto
        {
            TotalEarned = transactions.Where(t => t.Type == "Earned").Sum(t => t.Credits),
            TotalSpent = Math.Abs(transactions.Where(t => t.Type == "Spent").Sum(t => t.Credits)),
            TotalAdjustments = transactions.Where(t => t.Type == "Adjusted").Sum(t => t.Credits),
            NetCredits = transactions.Sum(t => t.Credits),
            TransactionCount = transactions.Count
        };

        return Ok(new { success = true, data = summary, message = "" });
    }

    [HttpGet("commissions/transactions")]
    public async Task<IActionResult> GetCommissionTransactions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return Unauthorized(new { success = false, message = "User not found." });

        pageSize = Math.Min(pageSize, 50);
        page = Math.Max(page, 1);

        var query = _context.LeadCreditTransactions
            .AsNoTracking()
            .Include(t => t.CreatedByNavigation);

        IQueryable<EliteLeads.Domain.Entities.LeadCreditTransaction> filtered = user.AgencyId.HasValue
            ? query.Where(t => t.AgencyId == user.AgencyId)
            : query.Where(t => t.UserId == userId);

        var totalCount = await filtered.CountAsync();
        var rawItems = await filtered
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rawItems.Select(t => new CommissionTransactionDto
        {
            TransactionId = t.TransactionId,
            Type = t.Type,
            Credits = t.Credits,
            Reason = t.Reason,
            PerformedByName = t.CreatedByNavigation?.FullName ?? t.CreatedByNavigation?.UserName,
            CreatedAt = t.CreatedAt.ToString("O")
        }).ToList();

        return Ok(new
        {
            success = true,
            data = new CommissionTransactionsPagedDto
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            },
            message = ""
        });
    }

    [HttpGet("payouts")]
    public async Task<IActionResult> GetPayoutRecords(
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return Unauthorized(new { success = false, message = "User not found." });

        pageSize = Math.Min(pageSize, 50);
        page = Math.Max(page, 1);

        var query = _context.PayoutRecords.AsNoTracking();
        query = user.AgencyId.HasValue
            ? query.Where(p => p.AgencyId == user.AgencyId)
            : query.Where(p => false);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status);

        var totalCount = await query.CountAsync();
        var rawItems = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rawItems.Select(p => new PayoutRecordDto
        {
            PayoutId = p.PayoutId,
            Amount = p.Amount,
            Currency = p.Currency,
            Status = p.Status,
            Period = p.Period,
            Method = p.Method,
            Notes = p.Notes,
            CreatedAt = p.CreatedAt.ToString("O"),
            ProcessedAt = p.ProcessedAt?.ToString("O")
        }).ToList();

        return Ok(new
        {
            success = true,
            data = new PayoutRecordsPagedDto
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
