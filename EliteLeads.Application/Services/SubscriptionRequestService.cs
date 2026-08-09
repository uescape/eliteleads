// EliteLeads.Application/Services/SubscriptionRequestService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EliteLeads.Application.Services;

public class SubscriptionRequestService : ISubscriptionRequestService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;

    public SubscriptionRequestService(
        EliteLeadsDbContext context,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
    }

    public async Task<ApiResponse<SubscriptionRequestDto>> CreateAsync(CreateSubscriptionRequestDto dto, long userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("User not found.");

        var plan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanId == dto.RequestedPlanId && p.IsActive);
        if (plan == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Plan not found or inactive.");

        var hasPending = await _context.SubscriptionRequests
            .AnyAsync(r => r.UserId == userId && r.Status == "Pending");
        if (hasPending)
            return ApiResponse<SubscriptionRequestDto>.Fail("You already have a pending request.");

        if (!string.IsNullOrWhiteSpace(dto.RequestedAgencyName) && user.AgencyId != null)
            return ApiResponse<SubscriptionRequestDto>.Fail("You are already part of an agency.");

        var request = new SubscriptionRequest
        {
            UserId = userId,
            RequestedPlanId = dto.RequestedPlanId,
            RequestedAgencyName = string.IsNullOrWhiteSpace(dto.RequestedAgencyName) ? null : dto.RequestedAgencyName.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _context.SubscriptionRequests.Add(request);
        await _context.SaveChangesAsync();

        var superAdmins = await _userManager.GetUsersInRoleAsync("SuperAdmin");
        foreach (var admin in superAdmins)
        {
            await _notificationService.CreateAsync(
                admin.Id, admin.AgencyId ?? 0, "SubscriptionRequestCreated",
                "New subscription request",
                $"{user.FullName ?? user.Email} requested {plan.PlanName}" +
                    (request.RequestedAgencyName != null ? $" (agency: {request.RequestedAgencyName})" : "") + ".",
                nameof(SubscriptionRequest), request.SubscriptionRequestId);
        }

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, user, plan), "Request submitted.");
    }

    public async Task<ApiResponse<List<SubscriptionRequestDto>>> GetPendingAsync()
    {
        var requests = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .Where(r => r.Status == "Pending")
            .OrderBy(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<SubscriptionRequestDto>>.Ok(
            requests.Select(r => MapToDto(r, r.User, r.RequestedPlan)).ToList());
    }

    public async Task<ApiResponse<List<SubscriptionRequestDto>>> GetMyRequestsAsync(long userId)
    {
        var requests = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<SubscriptionRequestDto>>.Ok(
            requests.Select(r => MapToDto(r, r.User, r.RequestedPlan)).ToList());
    }

    public async Task<ApiResponse<SubscriptionRequestDto>> ApproveAsync(long requestId, long reviewerId)
    {
        var request = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .FirstOrDefaultAsync(r => r.SubscriptionRequestId == requestId);

        if (request == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Request not found.");
        if (request.Status != "Pending")
            return ApiResponse<SubscriptionRequestDto>.Fail("Request already processed.");

        var user = request.User;
        if (user.IsActive == false)
            return ApiResponse<SubscriptionRequestDto>.Fail("User is deactivated.");

        if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))
        {
            user.SubscriptionPlanId = request.RequestedPlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;

            // Pro-tier solo subscribers get a working role so they can actually reach
            // Lead Center/Workflow/Marketplace — "Viewer" (the only role a solo user
            // otherwise ever holds) is excluded from all three. Free stays Viewer.
            if (request.RequestedPlan.PlanName == "Pro" && !await _userManager.IsInRoleAsync(user, "Sales Rep"))
                await _userManager.AddToRoleAsync(user, "Sales Rep");
        }
        else
        {
            // Re-check at approval time (not just at request-creation time in CreateAsync).
            // Guards against two scenarios: (1) retrying approval after a partial failure below
            // left the user already pointed at an agency but the request still Pending, which
            // would otherwise create a second, duplicate Agency and leave leads orphaned on the
            // first one (their AgencyId is no longer null, so the migration filter below would
            // no longer match them); (2) a TOCTOU race where the user joined a different agency
            // between requesting and being approved.
            if (user.AgencyId != null)
                return ApiResponse<SubscriptionRequestDto>.Fail("User already belongs to an agency.");

            // NOTE: EF Core's InMemory provider (used across this test suite) does not support
            // real relational transactions. Only wrap these mutations in a transaction when
            // running against a relational provider (mirrors the ExecuteUpdateAsync workaround
            // below, which exists for the same reason); against InMemory, run the same code
            // without one so both providers execute an identical code path.
            IDbContextTransaction? transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync()
                : null;
            try
            {
                var agency = new Agency
                {
                    AgencyName = request.RequestedAgencyName,
                    OwnerUserId = user.Id,
                    SubscriptionPlanId = request.RequestedPlanId,
                    SubscriptionStatus = "Active",
                    SubscriptionStart = DateTime.UtcNow,
                    MaxUsers = request.RequestedPlan.MaxUsers,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Agencies.Add(agency);
                await _context.SaveChangesAsync();

                user.AgencyId = agency.AgencyId;

                // NOTE: ExecuteUpdateAsync is not supported by the EF Core InMemory provider
                // used across this test suite (a permanent InMemory limitation, not relational-
                // provider-specific). Fetch-and-update instead so the same code path works
                // against both InMemory (tests) and SQL Server (production). These changes are
                // persisted by the shared SaveChangesAsync() below, alongside user.AgencyId and
                // request.Status.
                var leadsToMigrate = await _context.Leads
                    .Where(l => l.OwnerId == user.Id && l.AgencyId == null)
                    .ToListAsync();
                foreach (var lead in leadsToMigrate)
                {
                    lead.AgencyId = agency.AgencyId;
                }

                foreach (var role in new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" })
                {
                    if (!await _userManager.IsInRoleAsync(user, role))
                        await _userManager.AddToRoleAsync(user, role);
                }

                if (transaction != null)
                    await transaction.CommitAsync();
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        request.Status = "Approved";
        request.ReviewedBy = reviewerId;
        request.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            user.Id, user.AgencyId ?? 0, "SubscriptionRequestApproved",
            "Subscription request approved",
            $"Your request for {request.RequestedPlan.PlanName} has been approved.",
            nameof(SubscriptionRequest), request.SubscriptionRequestId);

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, user, request.RequestedPlan), "Request approved.");
    }

    public async Task<ApiResponse<SubscriptionRequestDto>> RejectAsync(long requestId, string reason, long reviewerId)
    {
        var request = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .FirstOrDefaultAsync(r => r.SubscriptionRequestId == requestId);

        if (request == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Request not found.");
        if (request.Status != "Pending")
            return ApiResponse<SubscriptionRequestDto>.Fail("Request already processed.");

        request.Status = "Rejected";
        request.RejectionReason = reason;
        request.ReviewedBy = reviewerId;
        request.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            request.User.Id, request.User.AgencyId ?? 0, "SubscriptionRequestRejected",
            "Subscription request rejected",
            $"Your request for {request.RequestedPlan.PlanName} was rejected: {reason}",
            nameof(SubscriptionRequest), request.SubscriptionRequestId);

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, request.User, request.RequestedPlan), "Request rejected.");
    }

    private static SubscriptionRequestDto MapToDto(SubscriptionRequest r, ApplicationUser user, SubscriptionPlan plan)
    {
        return new SubscriptionRequestDto
        {
            SubscriptionRequestId = r.SubscriptionRequestId,
            UserId = r.UserId,
            UserFullName = user.FullName ?? user.Email ?? string.Empty,
            UserEmail = user.Email ?? string.Empty,
            RequestedPlanId = r.RequestedPlanId,
            RequestedPlanName = plan.PlanName,
            RequestedAgencyName = r.RequestedAgencyName,
            Status = r.Status,
            RejectionReason = r.RejectionReason,
            CreatedAt = r.CreatedAt,
            ReviewedAt = r.ReviewedAt
        };
    }
}
