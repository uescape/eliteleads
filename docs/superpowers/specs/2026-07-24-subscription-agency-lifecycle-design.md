# Subscription Request → Approval → Agency Creation Lifecycle — Design

**Date:** 2026-07-24
**Status:** Approved (pending final review)
**Scope:** Full-stack — `EliteLeads.Core`, `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`
**Related docs:** `docs/SUBSCRIPTION_AGENCY_LIFECYCLE_GAP_ANALYSIS.md` (the gap analysis that motivated this spec), `docs/superpowers/specs/2026-04-04-multi-tenant-saas-platform-design.md` (original multi-tenant design — declared "lead migration on agency join" but never specified how a user actually creates/joins an agency; this spec fills that hole)

---

## Goal

Implement the missing front half of the subscription lifecycle: a user can request Pro or Agency tier (naming their agency if requesting Agency), a Super Admin reviews and approves/rejects the request, and on approval the system activates the plan or creates the agency and promotes the user — all without a payment gateway (manual admin approval only, matching how the rest of the app has no billing integration today).

Two entry points feed the same pipeline:
1. **At registration** — pick Free (default, today's behavior, unchanged) / Pro / Agency (with agency name).
2. **Later, from an existing solo account** — a "Request Agency Upgrade" action (e.g. an existing Pro solo user later deciding to become an agency), and a "Request Pro" action for an existing Free user.

Out of scope: real payment processing, changing an *existing* agency's plan (already handled by `SuperAdminService.UpdateAgencyPlanAsync`), request cooldowns (resubmission after rejection is immediate, no restriction).

---

## Data Model

### New entity: `SubscriptionRequest`

```csharp
public class SubscriptionRequest
{
    public long SubscriptionRequestId { get; set; }
    public long UserId { get; set; }
    public long RequestedPlanId { get; set; }
    public string? RequestedAgencyName { get; set; }   // set only when requesting an Agency-tier plan
    public string Status { get; set; } = "Pending";    // Pending | Approved | Rejected (plain string, matches codebase convention — see WebhookEventQueue, PayoutRecord, LeadTask)
    public string? RejectionReason { get; set; }
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual SubscriptionPlan RequestedPlan { get; set; } = null!;
    public virtual ApplicationUser? ReviewedByNavigation { get; set; }
}
```

Whether a request is a solo-plan change or an agency upgrade is inferred from `RequestedAgencyName` being non-null — no separate request-type enum, to avoid state that can drift from the actual data. A user may have at most one `Pending` request at a time (service-enforced, not a DB constraint).

### Migration
New table `SubscriptionRequests` with FKs to `AspNetUsers` (twice: `UserId`, `ReviewedBy`) and `SubscriptionPlans`. Indexes on `(UserId, Status)` and `Status` (for the Super Admin pending-queue query).

---

## Service Layer

**New interface**: `ISubscriptionRequestService` / `SubscriptionRequestService` (`EliteLeads.Application/Services`)

```csharp
Task<ApiResponse<SubscriptionRequestDto>> CreateAsync(CreateSubscriptionRequestDto dto, long userId);
Task<ApiResponse<List<SubscriptionRequestDto>>> GetPendingAsync();
Task<ApiResponse<List<SubscriptionRequestDto>>> GetMyRequestsAsync(long userId);
Task<ApiResponse<SubscriptionRequestDto>> ApproveAsync(long requestId, long reviewerId);
Task<ApiResponse<SubscriptionRequestDto>> RejectAsync(long requestId, string reason, long reviewerId);
```

### `CreateAsync`
1. Validate `RequestedPlanId` references an `IsActive` plan.
2. Fail if the user already has a `Pending` request (`ApiResponse.Fail("You already have a pending request.")`).
3. Fail if `RequestedAgencyName` is set but the user already has `AgencyId != null` (`ApiResponse.Fail("You are already part of an agency.")`).
4. Insert the row, `Status = "Pending"`.
5. Notify: look up all users in the `SuperAdmin` role, call `NotificationService.CreateAsync` once per admin ("New subscription request from {user}").

### `ApproveAsync` (the core of the feature)
1. Load the request; fail with `ApiResponse.Fail("Request already processed.")` if `Status != "Pending"` (re-check inside the same operation to guard concurrent double-approval from two admin tabs).
2. **Solo-plan approval** (`RequestedAgencyName == null`): set `user.SubscriptionPlanId = RequestedPlanId`, `SubscriptionStatus = "Active"`, `SubscriptionStart = UtcNow`.
3. **Agency approval** (`RequestedAgencyName != null`):
   - Create the `Agency` row: `AgencyName` from the request, `OwnerUserId = user.Id`, `SubscriptionPlanId` from the request, `SubscriptionStatus = "Active"`, `SubscriptionStart = UtcNow`, `MaxUsers` from the plan's `MaxUsers`.
   - Set `user.AgencyId` to the new agency's id.
   - **Lead migration** (per the original 2026-04-04 design intent, never implemented): update all `Lead` rows where `OwnerId == user.Id` and `AgencyId == null` to the new `AgencyId`.
   - Assign roles Admin, Sales Manager, Sales Rep, Viewer to the user via a loop of `AddToRoleAsync` calls (matches the existing seeded-owner convention in `SeedData.cs`), after removing the default solo `Viewer`-only role.
4. Mark the request `Approved`, set `ReviewedBy`/`ReviewedAt = UtcNow`.
5. Notify the user ("Your subscription request was approved").

### `RejectAsync`
Mark `Rejected`, store `RejectionReason`, set `ReviewedBy`/`ReviewedAt`. No entity/role changes. Notify the user with the reason included in the message. The user may immediately submit a new `CreateAsync` request — no cooldown.

---

## API Endpoints

New controller `SubscriptionRequestsController`:

| Method | Route | Access | Notes |
|---|---|---|---|
| POST | `/api/subscription-requests` | Any authenticated user | Body: `{ requestedPlanId, requestedAgencyName? }` |
| GET | `/api/subscription-requests/mine` | Any authenticated user | Own request history |
| GET | `/api/super-admin/subscription-requests?status=Pending` | `SuperAdmin` | Queue listing |
| PUT | `/api/super-admin/subscription-requests/{id}/approve` | `SuperAdmin` | |
| PUT | `/api/super-admin/subscription-requests/{id}/reject` | `SuperAdmin` | Body: `{ reason }` |

---

## Registration & Pricing Integration

**Registration** (`RegisterDto` + `register.component`): add optional `PlanChoice` (`"Free" | "Pro" | "Agency"`, default `"Free"`) and `AgencyName` (required only if `PlanChoice == "Agency"`, client + server validated). `Free` path is unchanged from today. `Pro`/`Agency` paths: after the user is created (still lands as Free/Viewer immediately, same as today), `AuthService.RegisterAsync` calls `SubscriptionRequestService.CreateAsync` internally to open the `Pending` request. Dashboard shows a "Request Pending" indicator.

**Pricing page** (`pricing.component.ts`): replace the current dead-end `getCtaRoute()` (Pro/Team → `/contact`) with a real action. Authenticated users get a "Request Upgrade" button calling `POST /api/subscription-requests` (Team/Agency prompts inline for an agency name first). If the user already has a `Pending` request, the CTA is disabled and shows a "Request Pending" tag instead of re-submitting. Unauthenticated visitors still go to `/auth/register`, now carrying the chosen plan as a query param so registration pre-selects it.

**New Angular components**:
- `features/super-admin/components/subscription-request-list` — modeled on `agency-list`'s table/status-tag layout, with `user-list`'s action-button/confirm-dialog/toast pattern for Approve/Reject (Reject opens a small dialog to capture the reason).
- A small read-only "My Request Status" indicator near the existing plan-info display (e.g. profile page), showing Pending/Approved/Rejected + reason if rejected.

---

## Error Handling & Edge Cases

- Duplicate pending request → `ApiResponse.Fail`, no new row created.
- Requesting Agency while already an agency member → `ApiResponse.Fail`.
- Inactive/nonexistent plan → `ApiResponse.Fail` before creating the request.
- Approving a request for a deactivated user (`IsActive == false`) → `ApiResponse.Fail("User is deactivated.")` rather than throwing, since admins may process a backlog.
- Concurrent double-approval → re-check `Status == "Pending"` at approval time; the loser gets `ApiResponse.Fail("Request already processed.")`.
- Changing an *existing* agency's plan is explicitly out of scope — that's `SuperAdminService.UpdateAgencyPlanAsync`, unchanged by this feature.

---

## Testing

- **Unit tests** (`SubscriptionRequestServiceTests`, EF InMemory + Moq, following the `LeadServiceTests` pattern from the recent lead-visibility bug fix): create/duplicate-guard, reject-while-agency-member-guard, approve-solo-sets-plan, approve-agency-creates-agency-and-migrates-leads-and-assigns-roles, reject-sets-reason-and-notifies, concurrent-approval-guard.
- **Manual end-to-end verification**: register choosing Agency tier → confirm Pending state on dashboard → log in as Super Admin, approve from the new queue screen → confirm the Agency was created, the user's leads (if any) migrated, all four roles assigned, and the user can now reach Agency Admin screens (Agency Settings, Agency Members) → add a team member → run a lead through creation/pipeline, closing the loop the original gap analysis (`docs/SUBSCRIPTION_AGENCY_LIFECYCLE_GAP_ANALYSIS.md`) could not complete.
