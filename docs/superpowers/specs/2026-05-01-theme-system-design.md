# Theme System Redesign — Design Spec

**Date:** 2026-05-01  
**Status:** Approved

---

## Problem

The current theme system has two disconnected token layers that cause silent breakage across the entire app:

1. **`variables.css`** correctly defines `--primary-color`, `--bg-primary`, `--text-primary`, etc. under `:root[data-theme="light|dark"]` — used by most components.
2. **`styles.scss` and `layout.component.scss`** use 13 `--el-*` variables (`--el-sidebar`, `--el-topbar`, `--el-content-bg`, `--el-sidebar-text`, `--el-sidebar-hover`, `--el-sidebar-border`, `--el-sidebar-active-bg`, `--el-sidebar-active-text`, `--el-topbar-border`, `--el-topbar-text`, `--el-content-text`, `--el-content-border`, `--el-input-bg`) — **none of these are ever defined**. They always silently fall back to hardcoded values regardless of the selected theme.
3. `ThemeService` only supports `light`/`dark` — no colour themes. The sidebar swatches are cosmetic only.
4. The `el-theme-{key}` class applied to `app-layout` has no corresponding CSS rules.

**Result:** Sidebar, topbar, and body background never change colour. Dark mode toggle visually affects components but not the shell.

---

## Design Decisions

| Decision | Choice |
|---|---|
| Theme approach | Accent × Mode (6 accents, 2 modes, 12 combinations) |
| Mode control placement | Topbar toggle button (authenticated + public header) |
| Accent control placement | Sidebar footer swatches (authenticated layouts only) |
| Persistence | localStorage (immediate) + server sync (logged-in users) |
| Initialisation fallback | Device `prefers-color-scheme` if no saved preference |
| Public pages | Respect localStorage/device; no accent selector shown |
| Theme selector | Logged-in users only (accent swatches hidden on public pages) |

---

## Token Architecture

Two HTML attributes applied to `<html>`:

```html
<html data-theme="dark" data-accent="blue">
```

### `data-theme` — mode tokens (defined in `variables.css`)
Controls structural colours: sidebar background, topbar, content background, text, borders, card backgrounds, input backgrounds, shadows, scrollbar.

| Token | Light | Dark |
|---|---|---|
| `--el-sidebar` | `#0d2137` | `#080f1a` |
| `--el-sidebar-border` | `rgba(255,255,255,0.08)` | `rgba(255,255,255,0.06)` |
| `--el-sidebar-text` | `rgba(255,255,255,0.78)` | `rgba(255,255,255,0.70)` |
| `--el-sidebar-hover` | `rgba(255,255,255,0.07)` | `rgba(255,255,255,0.06)` |
| `--el-sidebar-active-bg` | `rgba(255,255,255,0.14)` | `rgba(255,255,255,0.12)` |
| `--el-topbar` | `#ffffff` | `#1e293b` |
| `--el-topbar-border` | `#e5e7eb` | `#334155` |
| `--el-topbar-text` | `#1e293b` | `#f1f5f9` |
| `--el-content-bg` | `#f0f4f8` | `#0f172a` |
| `--el-content-text` | `#1e293b` | `#f1f5f9` |
| `--el-content-border` | `#e2e8f0` | `#334155` |
| `--el-input-bg` | `#ffffff` | `#1e293b` |

All existing `--bg-primary`, `--text-primary`, `--border-color`, etc. tokens remain unchanged and continue to be driven by `data-theme`.

### `data-accent` — accent tokens (new section in `variables.css`)
Controls primary/secondary colour, active nav highlight, buttons, focus rings, links.

| Token | Blue | Purple | Green | Orange | Rose | Teal |
|---|---|---|---|---|---|---|
| `--primary-color` | `#2563eb` | `#7c3aed` | `#059669` | `#ea580c` | `#e11d48` | `#0891b2` |
| `--primary-dark` | `#1e40af` | `#5b21b6` | `#047857` | `#c2410c` | `#be123c` | `#0e7490` |
| `--primary-light` | `#60a5fa` | `#a78bfa` | `#34d399` | `#fb923c` | `#fb7185` | `#22d3ee` |
| `--secondary-color` | `#7c3aed` | `#ec4899` | `#0891b2` | `#7c3aed` | `#7c3aed` | `#059669` |
| `--el-sidebar-active-text` | `#93c5fd` | `#c4b5fd` | `#6ee7b7` | `#fdba74` | `#fda4af` | `#67e8f9` |

Dark-mode accent overrides (brighter shades for legibility):
- Under `:root[data-theme="dark"][data-accent="blue"]`: `--primary-color: #3b82f6`
- Under `:root[data-theme="dark"][data-accent="purple"]`: `--primary-color: #8b5cf6`
- Under `:root[data-theme="dark"][data-accent="green"]`: `--primary-color: #10b981`
- Under `:root[data-theme="dark"][data-accent="orange"]`: `--primary-color: #f97316`
- Under `:root[data-theme="dark"][data-accent="rose"]`: `--primary-color: #f43f5e`
- Under `:root[data-theme="dark"][data-accent="teal"]`: `--primary-color: #06b6d4`

---

## ThemeService Redesign

```typescript
type AccentKey = 'blue' | 'purple' | 'green' | 'orange' | 'rose' | 'teal';
type ModeKey  = 'light' | 'dark';

interface UserTheme {
  accent: AccentKey;
  mode:   ModeKey;
}
```

### Initialisation order (called in constructor)
1. Read `localStorage.getItem('el-theme')` → parse `{ accent, mode }`
2. If absent → read `window.matchMedia('(prefers-color-scheme: dark)')` for mode; default accent = `'blue'`
3. Apply immediately: `document.documentElement.setAttribute('data-theme', mode)` + `setAttribute('data-accent', accent)`
4. After login (called by `AuthService.storeAuth`) → `loadFromServer(user.themePreferences)` — applies and saves server preference

### Public methods
- `setMode(mode: ModeKey)` — sets `data-theme`, saves to localStorage, syncs to server if logged in
- `setAccent(accent: AccentKey)` — sets `data-accent`, saves to localStorage, syncs to server if logged in
- `toggleMode()` — flips light ↔ dark
- `activeMode(): ModeKey` — returns current mode (Signal)
- `activeAccent(): AccentKey` — returns current accent (Signal)
- `loadFromServer(pref: string | null)` — parses `"blue-dark"` format, applies, saves to localStorage

### Persistence format
- localStorage key: `el-theme`, value: `"blue-dark"` (accent-mode string)
- Server field: `ThemePreferences` on `ApplicationUser`, same `"blue-dark"` format
- Sync endpoint: `PUT /api/users/me/preferences` body `{ themePreferences: "blue-dark" }`

---

## Backend Changes

### Database
- Add `ThemePreferences nvarchar(50) NULL DEFAULT NULL` to `ApplicationUsers` table
- EF migration: `AddThemePreferencesToUser`

### DTOs
- `UserResponseDto` gains `string? ThemePreferences`
- `UpdateUserPreferencesDto` — `{ ThemePreferences: string }`

### Endpoint
```
PUT /api/users/me/preferences
[Authorize]
Body: { "themePreferences": "blue-dark" }
Response: ApiResponse<UserResponseDto>
```

### Auth response
`AuthResponse` (returned on login) already includes `user: UserInfo`. Add `ThemePreferences` to `UserInfo` DTO so Angular can apply it immediately on login without a second API call.

---

## UI Controls

### Authenticated `LayoutComponent` (sidebar + topbar)

**Topbar** — existing mode toggle button:
- Already renders `pi-sun` / `pi-moon` and calls `toggleMode()`
- No change required — just needs ThemeService to actually work

**Sidebar footer** — replace broken swatches with:
```html
<div class="theme-footer">
  <span class="theme-label">Accent</span>
  <div class="accent-swatches">
    <!-- 6 circles, one per accent key -->
    <button class="swatch" [class.active]="themeService.activeAccent() === 'blue'"
            (click)="themeService.setAccent('blue')"
            style="--sw-color: var(--accent-swatch-blue)"></button>
    <!-- ... repeated for each accent ... -->
  </div>
</div>
```
- Each swatch: 18px circle, active state = white 2px ring
- Accent swatch colours are static hex values (not CSS vars) so they're visible regardless of accent

### `SuperAdminLayoutComponent`
- Same sidebar footer swatch strip
- Same topbar mode toggle

### `PublicHeaderComponent`
- Keep existing `☀/🌙` toggle button — calls `themeService.toggleMode()`
- No accent swatches (hidden on public pages)

### Login / Register
- No controls at all — theme is applied silently from localStorage/device
- The split-screen layout already uses `var(--bg-primary)` etc. — works automatically once tokens are defined

---

## Responsive Fixes

Addressed alongside theme system since we're touching layout components:

### Sidebar (main + super admin)
- Collapse to icon-only at `<992px` — already works, verify after changes
- Super admin layout: add mobile hamburger + `p-drawer` (same pattern as main `LayoutComponent`)
- Minimum sidebar width on mobile: 0 (fully hidden, shown via drawer)

### Tables (global fix)
- Wrap all `p-table` usages in a `.table-responsive` container:
  ```scss
  .table-responsive { overflow-x: auto; -webkit-overflow-scrolling: touch; }
  ```
- Applied via global `styles.scss` rule targeting PrimeNG table wrapper

### Page grids
- Ensure all `grid-template-columns: repeat(auto-fill, minmax(Xpx, 1fr))` use sensible minimums (≥240px for stat cards, ≥280px for data cards)
- Pages that use fixed pixel widths for side panels: switch to `min(340px, 100%)` pattern

### Auth pages
- Already responsive (max-width: 500px, 900px breakpoint for split)
- Verify on 320px

### Public pages
- Landing, pricing, contact: already have `@media (max-width: 768px)` breakpoints
- Verify no horizontal scroll on 375px

---

## Files Changed

| File | Change |
|---|---|
| `src/app/core/styles/variables.css` | Add all 12 `--el-*` definitions under `[data-theme]`; add `[data-accent]` blocks for 6 accents + dark overrides |
| `src/app/core/services/theme.service.ts` | Full rewrite — `UserTheme`, `AccentKey`, device detection, server sync |
| `src/app/core/models/auth.model.ts` | Add `themePreferences?: string` to `UserInfo` |
| `src/app/core/services/auth.service.ts` | Call `themeService.loadFromServer(user.themePreferences)` after successful login |
| `src/app/layout/layout.component.html` | Update sidebar footer swatches to use new accent API |
| `src/app/layout/layout.component.scss` | Remove hardcoded sidebar/topbar colours; they now come from `--el-*` tokens |
| `src/app/layout/super-admin-layout/super-admin-layout.component.html` | Add sidebar swatches + mobile hamburger |
| `src/app/layout/super-admin-layout/super-admin-layout.component.scss` | Remove hardcoded `$sidebar-bg` etc.; use `--el-*` tokens |
| `src/styles.scss` | Fix `--el-content-bg` / `--el-content-text` references; add `.table-responsive` |
| `EliteLeads.Domain/Entities/ApplicationUser.cs` | Add `ThemePreferences` property |
| `EliteLeads.Application/DTOs/UserDto.cs` | Add `ThemePreferences?` to `UserResponseDto`; add `UpdateUserPreferencesDto` |
| `EliteLeads.Application/Interfaces/IUserService.cs` | Add `UpdateThemePreferencesAsync` |
| `EliteLeads.Application/Services/UserService.cs` | Implement `UpdateThemePreferencesAsync` |
| `EliteLeads.API/Controllers/UsersController.cs` | Add `PUT /api/users/me/preferences` endpoint |
| `EliteLeads.API/Migrations/` | New migration `AddThemePreferencesToUser` |

---

## Acceptance Criteria

- [ ] Toggling light/dark changes sidebar background, topbar, content background, and all component colours simultaneously with no hardcoded fallbacks
- [ ] Selecting an accent colour (e.g. Purple) changes all primary buttons, links, active nav items, and focus rings app-wide
- [ ] Theme survives page refresh (localStorage)
- [ ] Theme preference is saved to server after any change (logged-in users)
- [ ] On fresh login, server preference overrides localStorage and is applied before first paint
- [ ] On a device with `prefers-color-scheme: dark`, a first-time visitor gets dark mode by default
- [ ] Public pages (landing, pricing, contact, login, register) respect theme but show no accent selector
- [ ] Super admin section has the same accent swatches and mode toggle
- [ ] All tables scroll horizontally on mobile without breaking layout
- [ ] No horizontal overflow on 375px viewport in any section
- [ ] Super admin layout has a mobile drawer on small screens
