# Subscription → Agency → Role → Lead Workflow: Gap Analysis

**Date:** 2026-07-18
**Scope:** Live end-to-end testing of the intended lifecycle — a single user subscribes to Pro, a super admin approves it, the user requests an agency upgrade (naming the agency), gets promoted to Agency Admin, adds team members with different roles, and each role processes leads — to find gaps before planning fixes.
**Method:** Live browser testing (Playwright) against the running dev stack (API `https://localhost:7100`, Angular `http://localhost:4200`) plus direct code inspection of the services/controllers involved. Not a static code review — every finding below was reproduced by clicking through the actual app or by inspecting the actual network request/response.

## Executive summary

The first four steps of the intended lifecycle — **request Pro → super admin approves → define agency name → promote to Agency Admin** — are not gaps in an existing flow. They are **not implemented anywhere in the codebase**. There is no endpoint, service method, or UI screen, for any role including Super Admin, that can create an Agency at runtime or change a user's plan/agency after their account is created. The only thing that currently creates an Agency or assigns a plan is a one-time database seed script.

Separately, while testing the parts that *do* work (agency admin adding members, role-based lead workflows), live testing surfaced a **critical, universal bug**: newly created leads never appear in the Lead List/Search view for any role, including the agency owner — the record is saved (`201 Created`) but is unreachable afterward, even by direct name search. This breaks the core "create and work a lead" loop the rest of this exercise depends on.

Findings are grouped: **A** (subscription/agency lifecycle — missing), **B** (RBAC/permission surface — bugs and open questions), **C** (core lead workflow — critical bug).

---

## Test accounts used

| Email | Role | Notes |
|---|---|---|
| `gaptest.solo@example.com` | Viewer (self-registered) | Created live to test the solo→Pro→Agency path |
| `superadmin@eliteleads.com` | SuperAdmin | Seeded |
| `admin@example.com` | Admin (owns "EliteLeads Demo Agency", Team plan) | Seeded |
| `gaptest.rep@example.com` | Sales Rep | Added live via Agency Members → Add Member |

These are left in the dev database from this session — flag if you want them cleaned up.

---

## A. Subscription & Agency Lifecycle — not implemented

> **Resolved (2026-08-04).** Findings A1–A4 are addressed by the subscription/agency
> lifecycle feature implemented on branch `feat/subscription-agency-lifecycle`. See
> `docs/superpowers/specs/2026-07-24-subscription-agency-lifecycle-design.md` for the
> design and `docs/superpowers/plans/2026-07-24-subscription-agency-lifecycle.md` for
> the implementation plan. Summary of what landed:
> - A new `SubscriptionRequest` entity/service/controller backs a self-service
>   request → SuperAdmin approve/reject workflow (closes A1's core gap and all of A2),
>   reachable from both the Pricing page CTA and the registration form's plan-choice
>   dropdown.
> - Approving an Agency-tier request creates the `Agency` row at runtime, migrates the
>   requester's existing leads into it, and grants them the full Admin/Sales
>   Manager/Sales Rep/Viewer role set (closes A3 and A4) — no new-account requirement.
> - **Also fixed**, discovered during this feature's live end-to-end verification:
>   registration never assigned a default "Free" `SubscriptionPlanId` to new users
>   (the "not even Free is actually assigned" detail called out in A1 below) — this was
>   a distinct bug from A1's core gap and is now fixed in `AuthService.RegisterAsync`.
>
> A2's other Super Admin nav gaps (no standalone user directory, no way to browse/edit
> a non-agency user's plan directly) remain as noted below — the SubscriptionRequest
> queue screen is additive, not a replacement for those.

### A1. No self-service subscription request (Critical)
- **Current behavior:** Registration (`RegisterDto` / `AuthService.RegisterAsync`) takes only name/email/password. Every new user is created with `SubscriptionPlanId = null` and role **Viewer**, no plan at all — not even Free is actually assigned as a row reference.
- On the Pricing page, the "Start Free Trial" / "Upgrade to Pro" CTA (`pricing.component.ts: getCtaRoute()`) always routes to `/contact` — a generic, unauthenticated-looking contact form. Confirmed live: clicking it from a logged-in Viewer account drops you into `ContactComponent` with blank Name/Email fields — **no session context, no plan interest, no linkage back to the account**.
- **Expected behavior:** Some concrete mechanism (self-serve checkout, or at minimum a linked "upgrade request" tied to the user) that creates a real, trackable request for a plan change.
- **Root cause:** `SubscriptionPlansController` only exposes SuperAdmin CRUD on plan *definitions* (price/limits/features); there is no controller/service method anywhere that assigns a `SubscriptionPlanId` to an individual user after creation.
- **Recommendation:** Design a real request/approval object (see A2) and wire the Pricing CTA to it instead of `/contact`.

### A2. No super-admin approval workflow (Critical)
- **Current behavior:** `SubscriptionStatus` (`Active/Expired/Trial` per the code comment) is a free-text string column on both `ApplicationUser` and `Agency`. Grepping the entire codebase, **no code path ever sets it to anything resembling "Pending"**, and there is no approve/reject endpoint. `SuperAdminController`/`SuperAdminService` exposes exactly: platform overview, list/view agencies, `UpdateAgencyPlanAsync` (directly overwrite an *existing* agency's plan), `OverrideAgencyQuotaAsync`, `AdjustAgencyCreditAsync`. Confirmed live — the Super Admin nav has only Platform Overview / Agencies / Subscription Plans / Masking Config / Marketplace Config. No pending-requests screen, no contact-submissions inbox, no way to see or act on `gaptest.solo@example.com` at all (they don't belong to an agency, and there's no standalone user directory in Super Admin).
- **Expected behavior:** A super admin should be able to see and approve/reject a pending plan or agency request.
- **Recommendation:** New `PendingSubscriptionRequest`-style entity + queue UI, or at minimum extend `SuperAdminService` with a way to browse and modify solo (non-agency) users' plans directly.

### A3. No way to create an Agency at runtime (Critical)
- **Current behavior:** The only place an `Agency` row is ever created is `SeedData.SeedDefaultAgencyAsync`, a one-time seed hardcoded to make `admin@example.com` the owner of "EliteLeads Demo Agency" on the Team plan. `grep -rn "new Agency("` across the entire repo returns exactly one hit — that seed method. There is no `CreateAgencyAsync`, no "Create Agency" button anywhere in the UI (confirmed: the Super Admin → Agencies table has no "New" action, only "View details" on the single existing row), and `AgencyDashboardController`/`AgenciesController` all assume `user.AgencyId` already exists.
- **Expected behavior:** A user (or a super admin acting on their behalf) should be able to create a new Agency, naming it, at the point they're approved for an agency-tier plan.
- **Recommendation:** New endpoint (e.g. `POST /api/agencies`) that creates the Agency row, sets the requesting user as `OwnerUserId`, and assigns them the Admin role.

### A4. No way to promote/move an existing user into an Agency (Critical)
- **Current behavior:** `UserService.UpdateUserAsync` only ever touches `FullName`, `Email`, `IsActive`. It cannot set `AgencyId` or `SubscriptionPlanId`. `CreateUserAsync` accepts an `AgencyId`, but only at *creation* time — it's used by an existing Agency Admin adding a brand-new member into their own agency, not for moving an already-registered solo user into one. Checked every controller under `EliteLeads.API/Controllers` — none expose a "change my agency" or "assign user to agency" action, for any role including SuperAdmin.
- **Expected behavior:** Once approved, the existing solo user (with their leads/history) should become the owner/admin of their new agency — not require a brand-new account.
- **Recommendation:** Extend A3's new-agency endpoint to set `AgencyId` + promote the calling user's role to Admin, rather than only supporting brand-new invited members.

**Net effect of A1–A4:** live-testing the described lifecycle end-to-end is not possible today; a solo user hits a dead end at a static Contact form and stays on no-plan/Viewer forever. This isn't a rough edge — it's the entire front half of the feature.

---

## B. RBAC / permission surface

### B1. Sales Rep gets a silent 403 on the Leads Search screen (Medium)
- **Current behavior:** Loading `/leads/search` as a Sales Rep fires `GET /api/users` (likely for an owner-filter dropdown) which 403s, because `UsersController.GetAllUsersAsync` is `[Authorize(Roles="Admin,Sales Manager,SuperAdmin")]` — Sales Rep isn't included. The page still renders the lead table, so functionally it's not blocking, but it's a console error and the owner filter (if present) silently has no options for this role.
- **Recommendation:** Either don't fire that call for roles that can't use it, or broaden the read-only case to return a scoped list (e.g. just the rep's own agency teammates) instead of 403ing.

### B2. Agency owner carries all four roles simultaneously (Low / worth confirming intent)
- **Observed:** `admin@example.com` (the seeded agency owner) shows roles "Admin, Sales Manager, Sales Rep, Viewer" — all four at once — in Agency Members. Not necessarily wrong (could be intentional so the owner has every permission), but worth confirming whether "Admin" alone should imply full access rather than stacking every role explicitly, since it makes the Members table confusing to read for other admins.

### B3. Leads Search shows the whole agency's leads with no visible "mine only" toggle (Low / open question)
- **Observed:** As the newly added Sales Rep, `/leads/search` showed all 20 agency leads (all owned by "System Admin"), no rep-specific scoping, even though a separate "My Active Pipeline" view exists. Could be intentional (agency-wide visibility for reps), but is worth confirming against actual product intent — a rep-only view showing only-assigned leads would be a more typical CRM pattern.

---

## C. Core lead workflow — critical, universal bug

### C1. Newly created leads are permanently invisible to the Lead List/Search, for every role (Critical)
- **Steps to reproduce:**
  1. Log in as any role that can create leads (tried: seeded Sales Rep `gaptest.rep@example.com`, and Agency owner `admin@example.com`).
  2. Leads → New Lead → fill First/Last name → Create.
  3. `POST /api/leads` returns `201` with a real record: `{"leadId":274,"firstName":"NetworkCheck","lastName":"Lead","ownerId":8,"ownerName":"Gap Test Rep", ...}`.
  4. The list auto-refreshes (`GET /api/leads?page=1&pageSize=20&sortDesc=true`) — response is `"totalCount":20"` with the exact same 20 pre-seeded leads as before creation. The new lead is absent.
  5. Full page reload: same result, still `totalCount: 20`.
  6. Direct name search (`GET /api/leads?search=NetworkCheck...`): `{"items":[],"totalCount":0}` — completely unreachable.
  7. Repeated as the Agency Admin (`admin@example.com`, the agency owner) — same result: `totalCount` stuck at 20 regardless of how many leads have actually been created.
- **Expected behavior:** A newly created lead should immediately appear in the list/search for its owner (and for the agency admin).
- **Root cause (not yet isolated — needs a debugging session):** Reproduced identically across two different users, ruling out a per-user RBAC scoping issue. Most likely candidates: a caching layer on the leads list/search query that isn't invalidated on write, or a query bug in the list endpoint that silently caps/filters to the original seed set. Needs `LeadService`/`LeadWorkflowService` list-query and any caching (`IMemoryCache`, response caching, EF query caching) inspected directly.
- **Recommendation:** Treat as a release blocker — this breaks the fundamental "create and work a lead" loop for every role, and would have blocked any further RBAC/workflow testing this exercise was meant to cover (pipeline, tasks, activities on a freshly created lead were untestable as a direct consequence).

---

## What this means for the rest of the exercise

Because of C1, deeper role-by-role lead-processing testing (assign, pipeline stage transitions, tasks/notes on a *newly created* lead) could not be meaningfully completed — there's no way to get a fresh lead into a workable state to exercise those flows. The parts that operate purely on pre-seeded data (agency member add/role assignment, viewing existing leads, RBAC route guards for Viewer) tested fine as documented above.

## Suggested next steps

1. Confirm with the user/product owner whether B2/B3 are intentional before scoping fixes.
2. Debug C1 first — it's small in surface area but blocks everything downstream, and re-run the rest of this lifecycle test once it's fixed.
3. Brainstorm and spec the actual subscription-request → approval → agency-creation → promotion feature (A1–A4) as a proper design doc, since it's new functionality, not a bug fix.
