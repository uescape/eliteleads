# Marketplace Browsing Screen & Solo-User Role Access — Design

**Date:** 2026-08-08
**Status:** Approved (pending final review)
**Scope:** Full-stack — `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`
**Related docs:** `docs/superpowers/specs/2026-07-24-subscription-agency-lifecycle-design.md` (the subscription request/approval pipeline this design extends), the access audit delivered 2026-08-05 (findings H-1, H-2, and the role-gate work done for H-4/H-3)

---

## Goal

Close findings H-1 and H-2 from the access audit:

- **H-1**: `MarketplaceController`/`MarketplaceService` are a complete, working backend — masked listings, a credit economy (earn by publishing, spend by acquiring), transactional acquisition — with a matching Angular service client (`marketplace.service.ts`) already wrapping most of it. But no screen anywhere in the app calls it. The only Marketplace UI that exists is `super-admin/marketplace-config`, which configures pricing/rules, not a place to actually browse and acquire a lead.
- **H-2**: every self-registered solo user (no agency) is permanently assigned only the "Viewer" role at registration, and nothing in the codebase ever elevates them. Viewer is excluded from `/leads/**` (Lead Center) and, as of the H-4 fix (2026-08-08), from `WorkflowController` too — so a solo user, even on a Pro plan whose `PlanInfoDto.CanUsePipeline` is `true`, has no reachable path to ever acquire or work a lead.

This design also extends scope, per explicit direction during brainstorming: the Marketplace pool today is peer-to-peer only (one agency publishes a lead it owns, another spends credits to acquire it) — there is no path for the platform itself to seed leads, despite a `UploadPlatformLeads` permission already seeded (and unused, like the rest of the permission table) for SuperAdmin. This design adds that path.

**Out of scope** (explicitly deferred, not silently dropped):
- Removing a role once granted (e.g. if a Pro user later downgrades to Free) — no existing code path does this for any role anywhere in the app; building one is a separate decision.
- Free-tier Marketplace access. `SubscriptionPlan.CanAccessMarketplace` is `true` for the Free plan today, but this design gates `MarketplaceController` to `Admin,Sales Manager,Sales Rep` (see "API access" below) — a deliberate trade-off agreed during brainstorming, not an oversight. Free's flag becomes unenforced/aspirational until a future pass decides Free tier should have real Marketplace access.
- Any UI for an agency to browse/manage what *it* has published (the existing `PublishLeadAsync` flow has no dedicated screen either — out of scope here, since H-1 is about acquiring, not publishing).

---

## Backend changes

### 1. Platform lead seeding (new)

A SuperAdmin-only import path that creates public-pool leads with no owning agency, so the pool isn't solely dependent on agencies choosing to publish.

**New endpoint**: `POST /api/leads/platform-import`, `[Authorize(Roles = "SuperAdmin")]`, `multipart/form-data` CSV upload — same shape as the existing `POST /api/leads/import` (agency import), reusing `LeadService`'s CSV-parsing logic (`ImportLeadsFromExcelAsync`) but a distinct code path:

```csharp
// ILeadService
Task<ImportResultDto> ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId);
```

Rows are inserted with:
- `AgencyId = null`
- `OwnerId = null`
- `IsPublic = true` (from creation — skips the normal "own it privately, then publish" step entirely, since these were never privately owned)

**No `LeadCreditTransaction` "Earned" row is created** for these rows — nobody published them, so per the brainstorm's pricing decision, no one earns credits for them. They otherwise behave exactly like any other public listing: same `MarketplaceConfig.CostToAcquireLead`, same masking in `GetListingsAsync`, same acquisition flow via the existing `AcquireLeadAsync` — no changes needed there.

Reuses `ImportResultDto` (`SuccessCount`/`Errors`) as its response shape, matching the existing agency-import UX.

### 2. Solo-user role elevation (H-2)

In `SubscriptionRequestService.ApproveAsync`'s solo-plan branch (`EliteLeads.Application/Services/SubscriptionRequestService.cs` — the `if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))` branch, currently sets only `SubscriptionPlanId`/`SubscriptionStatus`/`SubscriptionStart`), add:

```csharp
if (request.RequestedPlan.PlanName == "Pro" && !await _userManager.IsInRoleAsync(user, "Sales Rep"))
    await _userManager.AddToRoleAsync(user, "Sales Rep");
```

Mirrors the existing agency-branch pattern (`IsInRoleAsync` guard before `AddToRoleAsync`), just one role instead of four since there's no team. Free-tier approvals get no role change — they stay Viewer, identical to today's behavior. This is the only place role elevation happens; there's no separate "promote me" self-service action.

### 3. API access — `MarketplaceController` role gate

Add `[Authorize(Roles = "Admin,Sales Manager,Sales Rep")]` at the class level, matching `WorkflowController`'s existing gate (added for H-4). This is the "gate it now" choice from brainstorming: without it, a Free/Viewer solo user could still call `POST /api/marketplace/leads/{id}/acquire` directly even with no UI path to reach it, and — per H-4 — no way to ever open `/leads/pipeline` afterward to work what they acquired. Gating closes that dead end at the API layer, consistent with every other Lead Center capability.

**Nothing else on the backend changes.** `MarketplaceService`, `WorkflowController`, `PipelineKanbanComponent`'s backing service — all already correct for this use case; the only reason a solo Pro user couldn't use them was the role gate, which this design satisfies from the user side (elevation) rather than by loosening those controllers again.

---

## Frontend changes

### 1. Marketplace browsing screen (new)

- **Route**: `/leads/marketplace`, role-gated `Admin,Sales Manager,Sales Rep` in `app.routes.ts` (same list as the rest of `/leads/**`, and matching the new `MarketplaceController` gate above — no nav/guard mismatch, the exact class of bug the access audit found elsewhere).
- **Component**: `marketplace-listings.component.ts`, following the established shape of `LeadListComponent`/`SubscriptionRequestListComponent`:
  - `p-table` bound to `MarketplaceService.getListings` (already built — search, pagination, filter JSON all wired).
  - Filter panel matching the backend's existing `MarketplaceFilterDto` (name, title, company, published-date range).
  - "Acquire" `p-button` per row → `MarketplaceService.acquireLead`, with `next`/`error` toast handling (the pattern established in the Critical-findings fix wave — success toasts + row refresh, error toasts on failure, no dead `else` branches inside `next`).
  - Credit-balance widget in the header — `MarketplaceService.getCreditBalance` (already built), balance + a popover of the 10 most recent transactions it already returns.
- **Nav**: add a "Marketplace" entry to the `RoleMenus` seed for Admin/Sales Manager/Sales Rep (same table the frontend audit traced as the actual source of the sidebar, under the existing "Lead Center" group) — role list matches the route guard exactly.

### 2. SuperAdmin platform-lead upload screen (new)

- **Route**: `/super-admin/platform-leads`, alongside the existing `subscription-request-list` pattern (hardcoded link in `super-admin-layout.component.html`, `[authGuard, superAdminGuard]` on the parent — same convention as every other Super Admin screen).
- **Component**: CSV file-upload control reusing `BulkImportComponent`'s existing upload UI pattern, posting to `POST /api/leads/platform-import`, rendering the same `ImportResultDto` success/error summary that component already renders for agency imports.

### 3. No changes to `PipelineKanbanComponent` or anything else under `/leads/**`

Once a solo Pro user holds "Sales Rep," they reach the existing Pipeline board exactly the way an agency Sales Rep already does today — this design adds no new pipeline UI.

---

## Error handling & edge cases

| Case | Behavior |
|---|---|
| Empty marketplace pool | `GetListingsAsync` already returns an empty page cleanly — same PrimeNG empty-state pattern as `SubscriptionRequestListComponent`'s "No pending requests," reworded to "No leads available right now." |
| Insufficient credits | `AcquireLeadAsync` already returns `"Insufficient credits. You have X but need Y."` — surfaced via the standard error-toast pattern, nothing new. |
| CSV import errors (platform seeding) | Reuses `ImportResultDto`'s existing `SuccessCount`/`Errors` shape and `BulkImportComponent`'s existing result-summary rendering. |
| Pro request rejected, not approved | No role change — user stays Viewer, identical to today. |
| Pro user later downgrades to Free | Out of scope (see above) — role is not revoked; flagged as a known gap, not silently built. |
| Free/Viewer solo user calls the Marketplace API directly | Blocked by the new role gate — returns 403, same as any other role-gated endpoint in this app. |

---

## Testing

- **`SubscriptionRequestServiceTests`**: new test asserting Pro-tier solo approval grants "Sales Rep" (mirrors the existing agency-branch role-assignment test), plus a control case confirming Free-tier approval does *not* grant any role.
- **`LeadServiceTests`**: new test(s) for `ImportPlatformLeadsFromExcelAsync` — asserts imported rows land with `AgencyId == null`, `OwnerId == null`, `IsPublic == true`, and that no `LeadCreditTransaction` row is created.
- **Controller role gates**: no new backend tests — consistent with this codebase's established convention (controller-level `[Authorize(Roles=...)]` isn't unit-tested; verified via manual boot + curl, same as the H-4 fix).
- **Frontend**: no existing component-test convention in this codebase — verification is a live Playwright pass through the full lifecycle: SuperAdmin uploads a platform-lead CSV → a solo user requests Pro → SuperAdmin approves the request → the user opens the new Marketplace screen and acquires the platform-seeded lead → opens it in the existing Pipeline board → moves it through a stage.
