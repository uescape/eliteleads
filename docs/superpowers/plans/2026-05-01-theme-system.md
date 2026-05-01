# Theme System Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the broken CSS token system, add 6 accent colours × 2 modes, wire device-preference fallback, localStorage persistence, and server-side sync for logged-in users, then fix responsive layout breakage.

**Architecture:** Two HTML attributes (`data-theme`, `data-accent`) on `<html>` drive all CSS variables. The 13 orphaned `--el-*` variables get defined under `[data-theme]`. A rewritten `ThemeService` reads device preference → localStorage → server preference (on login). Sidebar accent swatches and topbar mode toggle are the only UI controls, shown to logged-in users only.

**Tech Stack:** Angular 18 standalone, CSS custom properties, PrimeNG DrawerModule, ASP.NET Core 10, EF Core migrations.

---

## File Map

| File | Change |
|---|---|
| `src/app/core/styles/variables.css` | Add `--el-*` defs to both `[data-theme]` blocks; add 6 `[data-accent]` blocks + dark overrides |
| `src/app/core/services/theme.service.ts` | Full rewrite — AccentKey, ModeKey, device pref, localStorage, server sync |
| `src/app/core/models/auth.model.ts` | Add `themePreferences?: string` to `UserInfo` |
| `src/app/core/services/auth.service.ts` | Inject ThemeService; call `loadFromServer` in `storeAuth` |
| `src/app/layout/layout.component.html` | Replace `themeService.themes` loop with accent swatches; fix `activeTheme()` → `activeMode()` |
| `src/app/layout/layout.component.ts` | Remove `onThemeChange`; keep `toggleMode` |
| `src/app/layout/super-admin-layout/super-admin-layout.component.ts` | Add ThemeService, DrawerModule, mobile state |
| `src/app/layout/super-admin-layout/super-admin-layout.component.html` | Add accent swatches + mobile hamburger + drawer |
| `src/app/layout/super-admin-layout/super-admin-layout.component.scss` | Replace `$sidebar-*` SCSS vars with `--el-*` CSS tokens |
| `src/app/layout/public-layout/public-header/public-header.component.ts` | `toggleTheme()` → `themeService.toggleMode()` |
| `src/styles.scss` | Add `.table-responsive`; fix `--el-content-bg` refs |
| `EliteLeads.Core/Entities/ApplicationUser.cs` | Add `ThemePreferences` property |
| `EliteLeads.Application/DTOs/AuthResponseDto.cs` | Add `ThemePreferences` to `UserInfoDto` |
| `EliteLeads.Application/DTOs/UserDto.cs` | Add `UpdateUserPreferencesDto`; add `ThemePreferences` to `UserResponseDto` |
| `EliteLeads.Application/Interfaces/IUserService.cs` | Add `UpdateThemePreferencesAsync` |
| `EliteLeads.Application/Services/UserService.cs` | Implement `UpdateThemePreferencesAsync` |
| `EliteLeads.Application/Services/AuthService.cs` | Map `user.ThemePreferences` into `UserInfoDto` in `LoginAsync` and `RefreshTokenAsync` |
| `EliteLeads.API/Controllers/UsersController.cs` | Add `PUT /api/users/me/preferences` |
| `EliteLeads.API/Migrations/` | New migration `AddThemePreferencesToUser` |

---

## Task 1: Define all CSS tokens in variables.css

**Files:**
- Modify: `src/app/core/styles/variables.css`

- [ ] **Step 1: Append `--el-*` tokens to the light block and dark block, then add accent blocks**

Open `src/app/core/styles/variables.css`. After the closing `}` of `:root[data-theme="dark"]`, append the following. Also add the two `--el-*` groups inside the existing light and dark blocks (before their closing `}`).

**Add inside `:root[data-theme="light"]` — before the closing `}`:**
```css
  /* ── Layout shell tokens (were orphaned, now defined) ── */
  --el-sidebar:             #0d2137;
  --el-sidebar-border:      rgba(255, 255, 255, 0.08);
  --el-sidebar-text:        rgba(255, 255, 255, 0.78);
  --el-sidebar-hover:       rgba(255, 255, 255, 0.07);
  --el-sidebar-active-bg:   rgba(255, 255, 255, 0.14);
  --el-sidebar-active-text: #93c5fd;
  --el-topbar:              #ffffff;
  --el-topbar-border:       #e5e7eb;
  --el-topbar-text:         #1e293b;
  --el-content-bg:          #f0f4f8;
  --el-content-text:        #1e293b;
  --el-content-border:      #e2e8f0;
  --el-input-bg:            #ffffff;
```

**Add inside `:root[data-theme="dark"]` — before the closing `}`:**
```css
  /* ── Layout shell tokens ── */
  --el-sidebar:             #080f1a;
  --el-sidebar-border:      rgba(255, 255, 255, 0.06);
  --el-sidebar-text:        rgba(255, 255, 255, 0.70);
  --el-sidebar-hover:       rgba(255, 255, 255, 0.06);
  --el-sidebar-active-bg:   rgba(255, 255, 255, 0.12);
  --el-sidebar-active-text: #93c5fd;
  --el-topbar:              #1e293b;
  --el-topbar-border:       #334155;
  --el-topbar-text:         #f1f5f9;
  --el-content-bg:          #0f172a;
  --el-content-text:        #f1f5f9;
  --el-content-border:      #334155;
  --el-input-bg:            #1e293b;
```

**Append after the closing `}` of `:root[data-theme="dark"]`:**
```css

/* ══════════════════════════════════════════════════════════
   ACCENT TOKENS  –  override primary/secondary per accent
   Order matters: [data-accent] comes after [data-theme] so
   it wins at equal specificity. Dark overrides use compound
   selector for higher specificity.
   ══════════════════════════════════════════════════════════ */

:root[data-accent="blue"] {
  --primary-color:          #2563eb;
  --primary-dark:           #1e40af;
  --primary-light:          #60a5fa;
  --secondary-color:        #7c3aed;
  --secondary-dark:         #5b21b6;
  --el-sidebar-active-text: #93c5fd;
}
:root[data-theme="dark"][data-accent="blue"] {
  --primary-color:          #3b82f6;
  --primary-light:          #93c5fd;
}

:root[data-accent="purple"] {
  --primary-color:          #7c3aed;
  --primary-dark:           #5b21b6;
  --primary-light:          #a78bfa;
  --secondary-color:        #ec4899;
  --secondary-dark:         #be185d;
  --el-sidebar-active-text: #c4b5fd;
}
:root[data-theme="dark"][data-accent="purple"] {
  --primary-color:          #8b5cf6;
  --primary-light:          #c4b5fd;
}

:root[data-accent="green"] {
  --primary-color:          #059669;
  --primary-dark:           #047857;
  --primary-light:          #34d399;
  --secondary-color:        #0891b2;
  --secondary-dark:         #0e7490;
  --el-sidebar-active-text: #6ee7b7;
}
:root[data-theme="dark"][data-accent="green"] {
  --primary-color:          #10b981;
  --primary-light:          #6ee7b7;
}

:root[data-accent="orange"] {
  --primary-color:          #ea580c;
  --primary-dark:           #c2410c;
  --primary-light:          #fb923c;
  --secondary-color:        #7c3aed;
  --secondary-dark:         #5b21b6;
  --el-sidebar-active-text: #fdba74;
}
:root[data-theme="dark"][data-accent="orange"] {
  --primary-color:          #f97316;
  --primary-light:          #fdba74;
}

:root[data-accent="rose"] {
  --primary-color:          #e11d48;
  --primary-dark:           #be123c;
  --primary-light:          #fb7185;
  --secondary-color:        #7c3aed;
  --secondary-dark:         #5b21b6;
  --el-sidebar-active-text: #fda4af;
}
:root[data-theme="dark"][data-accent="rose"] {
  --primary-color:          #f43f5e;
  --primary-light:          #fda4af;
}

:root[data-accent="teal"] {
  --primary-color:          #0891b2;
  --primary-dark:           #0e7490;
  --primary-light:          #22d3ee;
  --secondary-color:        #059669;
  --secondary-dark:         #047857;
  --el-sidebar-active-text: #67e8f9;
}
:root[data-theme="dark"][data-accent="teal"] {
  --primary-color:          #06b6d4;
  --primary-light:          #67e8f9;
}
```

- [ ] **Step 2: Verify no `--el-*` variables remain undefined**

```bash
grep -rn "var(--el-" frontend/eliteleads-ui/src --include="*.scss" --include="*.css" | grep -v node_modules | sed 's/.*var(--el-\([^,)]*\).*/--el-\1/' | sort -u
```

Every printed variable name must now be defined in `variables.css`. Cross-check against the list: `--el-sidebar`, `--el-sidebar-border`, `--el-sidebar-text`, `--el-sidebar-hover`, `--el-sidebar-active-bg`, `--el-sidebar-active-text`, `--el-topbar`, `--el-topbar-border`, `--el-topbar-text`, `--el-content-bg`, `--el-content-text`, `--el-content-border`, `--el-input-bg`.

- [ ] **Step 3: Commit**
```bash
git add src/app/core/styles/variables.css
git commit -m "fix: define all --el-* tokens and add [data-accent] colour palettes"
```

---

## Task 2: Rewrite ThemeService

**Files:**
- Modify: `src/app/core/services/theme.service.ts`

- [ ] **Step 1: Replace the entire file**

`src/app/core/services/theme.service.ts`:
```typescript
import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export type AccentKey = 'blue' | 'purple' | 'green' | 'orange' | 'rose' | 'teal';
export type ModeKey   = 'light' | 'dark';

export interface AccentOption {
  key:   AccentKey;
  color: string;
  name:  string;
}

@Injectable({ providedIn: 'root' })
export class ThemeService {

  /** Kept for backward compat — PublicHeaderComponent subscribes to this */
  private modeSubject = new BehaviorSubject<ModeKey>(this.resolveInitialMode());
  public  theme$: Observable<ModeKey> = this.modeSubject.asObservable();

  private modeSignal   = signal<ModeKey>(this.resolveInitialMode());
  private accentSignal = signal<AccentKey>(this.resolveInitialAccent());

  readonly accents: AccentOption[] = [
    { key: 'blue',   color: '#2563eb', name: 'Blue'   },
    { key: 'purple', color: '#7c3aed', name: 'Purple' },
    { key: 'green',  color: '#059669', name: 'Green'  },
    { key: 'orange', color: '#ea580c', name: 'Orange' },
    { key: 'rose',   color: '#e11d48', name: 'Rose'   },
    { key: 'teal',   color: '#0891b2', name: 'Teal'   },
  ];

  constructor(private http: HttpClient) {
    this.applyToDOM(this.modeSignal(), this.accentSignal());
  }

  // ── Getters ────────────────────────────────────────────────────────────

  activeMode():   ModeKey   { return this.modeSignal();   }
  activeAccent(): AccentKey { return this.accentSignal(); }

  // ── Setters ────────────────────────────────────────────────────────────

  setMode(mode: ModeKey): void {
    this.modeSignal.set(mode);
    this.modeSubject.next(mode);
    this.applyToDOM(mode, this.accentSignal());
    this.persist(mode, this.accentSignal());
  }

  setAccent(accent: AccentKey): void {
    this.accentSignal.set(accent);
    this.applyToDOM(this.modeSignal(), accent);
    this.persist(this.modeSignal(), accent);
  }

  toggleMode(): void {
    this.setMode(this.modeSignal() === 'dark' ? 'light' : 'dark');
  }

  /** Backward-compat alias used by PublicHeaderComponent */
  toggleTheme(): void { this.toggleMode(); }

  /** Called by AuthService after successful login */
  loadFromServer(pref: string | null): void {
    if (!pref) return;
    const parts  = pref.split('-');
    const accent = parts[0] as AccentKey;
    const mode   = parts[1] as ModeKey;
    if (!accent || !mode) return;
    this.modeSignal.set(mode);
    this.accentSignal.set(accent);
    this.modeSubject.next(mode);
    this.applyToDOM(mode, accent);
    localStorage.setItem('el-theme', pref);
  }

  /** Called by LayoutComponent.ngOnInit (keeps existing call working) */
  initTheme(): void {
    this.applyToDOM(this.modeSignal(), this.accentSignal());
  }

  // ── Private ────────────────────────────────────────────────────────────

  private resolveInitialMode(): ModeKey {
    const stored = this.readStored();
    if (stored) return stored.mode;
    if (typeof window !== 'undefined' &&
        window.matchMedia?.('(prefers-color-scheme: dark)').matches) {
      return 'dark';
    }
    return 'light';
  }

  private resolveInitialAccent(): AccentKey {
    return this.readStored()?.accent ?? 'blue';
  }

  private readStored(): { accent: AccentKey; mode: ModeKey } | null {
    try {
      const raw = localStorage.getItem('el-theme');
      if (!raw) return null;
      const [accent, mode] = raw.split('-') as [AccentKey, ModeKey];
      return accent && mode ? { accent, mode } : null;
    } catch { return null; }
  }

  private applyToDOM(mode: ModeKey, accent: AccentKey): void {
    document.documentElement.setAttribute('data-theme',  mode);
    document.documentElement.setAttribute('data-accent', accent);
  }

  private persist(mode: ModeKey, accent: AccentKey): void {
    const pref = `${accent}-${mode}`;
    localStorage.setItem('el-theme', pref);
    this.syncToServer(pref);
  }

  private syncToServer(pref: string): void {
    const token = localStorage.getItem('token');
    if (!token) return;
    this.http.put(
      `${environment.apiUrl}/users/me/preferences`,
      { themePreferences: pref }
    ).subscribe({ error: () => {} }); // silent — localStorage is source of truth
  }
}
```

- [ ] **Step 2: Build to verify TypeScript compiles**
```bash
cd frontend/eliteleads-ui && npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: zero errors.

- [ ] **Step 3: Commit**
```bash
git add src/app/core/services/theme.service.ts
git commit -m "feat: rewrite ThemeService — accent×mode, device pref, localStorage, server sync"
```

---

## Task 3: Backend — ThemePreferences entity + endpoint

**Files:**
- Modify: `EliteLeads.Core/Entities/ApplicationUser.cs`
- Modify: `EliteLeads.Application/DTOs/AuthResponseDto.cs`
- Modify: `EliteLeads.Application/DTOs/UserDto.cs`
- Modify: `EliteLeads.Application/Interfaces/IUserService.cs`
- Modify: `EliteLeads.Application/Services/UserService.cs`
- Modify: `EliteLeads.Application/Services/AuthService.cs`
- Modify: `EliteLeads.API/Controllers/UsersController.cs`
- Create: migration

- [ ] **Step 1: Add `ThemePreferences` to `ApplicationUser`**

In `EliteLeads.Core/Entities/ApplicationUser.cs`, add after `AgencyId`:
```csharp
public string? ThemePreferences { get; set; }
```

- [ ] **Step 2: Add `ThemePreferences` to `UserInfoDto` in `AuthResponseDto.cs`**

```csharp
public class UserInfoDto
{
    public long Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
    public string? ThemePreferences { get; set; }
}
```

- [ ] **Step 3: Add `ThemePreferences` to `UserResponseDto` and add `UpdateUserPreferencesDto`**

In `EliteLeads.Application/DTOs/UserDto.cs`, add `ThemePreferences` to `UserResponseDto`:
```csharp
public string? ThemePreferences { get; set; }
```

Append `UpdateUserPreferencesDto` at the end of the same file:
```csharp
public class UpdateUserPreferencesDto
{
    public string? ThemePreferences { get; set; }
}
```

- [ ] **Step 4: Add method to `IUserService`**

In `EliteLeads.Application/Interfaces/IUserService.cs`, add:
```csharp
Task<ApiResponse> UpdateThemePreferencesAsync(long userId, string? themePreferences);
```

- [ ] **Step 5: Implement in `UserService`**

In `EliteLeads.Application/Services/UserService.cs`, add the method and update `MapToDto`:
```csharp
public async Task<ApiResponse> UpdateThemePreferencesAsync(long userId, string? themePreferences)
{
    var user = await _userManager.FindByIdAsync(userId.ToString());
    if (user == null)
        return ApiResponse.Fail("User not found.");

    user.ThemePreferences = themePreferences;
    user.UpdatedAt = DateTime.UtcNow;
    await _userManager.UpdateAsync(user);
    return ApiResponse.Ok("Preferences updated.");
}
```

Also update `MapToDto` to include the new field:
```csharp
private static UserResponseDto MapToDto(ApplicationUser user, IList<string> roles)
{
    return new UserResponseDto
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FullName = user.FullName ?? string.Empty,
        UserName = user.UserName,
        IsActive = user.IsActive ?? true,
        LastLogin = user.LastLogin,
        CreatedAt = user.CreatedAt,
        Roles = roles.ToList(),
        AgencyId = user.AgencyId,
        ThemePreferences = user.ThemePreferences
    };
}
```

- [ ] **Step 6: Map `ThemePreferences` in `AuthService.cs` login and refresh flows**

In `EliteLeads.Application/Services/AuthService.cs`, find the `User = new UserInfoDto { ... }` block in both `LoginAsync` and `RefreshTokenAsync` and add `ThemePreferences = user.ThemePreferences` to each:
```csharp
User = new UserInfoDto
{
    Id = user.Id,
    Email = user.Email!,
    FullName = user.FullName ?? string.Empty,
    Roles = roles.ToList(),
    Permissions = permissions.ToList(),
    ThemePreferences = user.ThemePreferences
}
```

- [ ] **Step 7: Add endpoint to `UsersController`**

In `EliteLeads.API/Controllers/UsersController.cs`, add after the existing `ChangePassword` endpoint:
```csharp
[HttpPut("me/preferences")]
public async Task<IActionResult> UpdatePreferences([FromBody] UpdateUserPreferencesDto dto)
{
    var userId = GetCurrentUserId();
    var result = await _userService.UpdateThemePreferencesAsync(userId, dto.ThemePreferences);
    if (!result.Success)
        return BadRequest(result);
    return Ok(result);
}
```

- [ ] **Step 8: Create EF migration**
```bash
cd D:\Projects\EliteLeads
dotnet ef migrations add AddThemePreferencesToUser --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```
Expected: new file in `EliteLeads.API/Migrations/` with `AddColumn<string>("ThemePreferences" ...)`

- [ ] **Step 9: Build backend**
```bash
dotnet build EliteLeads.slnx 2>&1 | grep "error CS"
```
Expected: zero errors.

- [ ] **Step 10: Commit**
```bash
git add EliteLeads.Core/ EliteLeads.Application/ EliteLeads.API/
git commit -m "feat: add ThemePreferences to user — entity, DTOs, endpoint, migration"
```

---

## Task 4: Wire Angular auth → ThemeService

**Files:**
- Modify: `src/app/core/models/auth.model.ts`
- Modify: `src/app/core/services/auth.service.ts`

- [ ] **Step 1: Add `themePreferences` to `UserInfo`**

In `src/app/core/models/auth.model.ts`, update `UserInfo`:
```typescript
export interface UserInfo {
  id: number;
  email: string;
  fullName: string;
  roles: string[];
  permissions: string[];
  themePreferences?: string;
}
```

- [ ] **Step 2: Inject `ThemeService` into `AuthService` and call `loadFromServer`**

In `src/app/core/services/auth.service.ts`, update the constructor to inject `ThemeService` and update `storeAuth`:

```typescript
import { ThemeService } from './theme.service';

// In constructor:
constructor(
  private http: HttpClient,
  private permissionService: PermissionService,
  private themeService: ThemeService
) {
  const storedUser = this.getStoredUser();
  if (storedUser) {
    this.permissionService.load(storedUser.permissions ?? []);
  }
}

// Replace storeAuth:
private storeAuth(auth: AuthResponse): void {
  localStorage.setItem('token', auth.token);
  localStorage.setItem('refreshToken', auth.refreshToken);
  localStorage.setItem('user', JSON.stringify(auth.user));
  this.currentUserSubject.next(auth.user);
  this.permissionService.load(auth.user.permissions ?? []);
  this.themeService.loadFromServer(auth.user.themePreferences ?? null);
}
```

- [ ] **Step 3: Build to verify**
```bash
cd frontend/eliteleads-ui && npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: zero errors.

- [ ] **Step 4: Commit**
```bash
git add src/app/core/models/auth.model.ts src/app/core/services/auth.service.ts
git commit -m "feat: load server theme preference after login"
```

---

## Task 5: Update LayoutComponent sidebar swatches

**Files:**
- Modify: `src/app/layout/layout.component.html`
- Modify: `src/app/layout/layout.component.ts`

- [ ] **Step 1: Fix the root `app-layout` class binding**

In `layout.component.html` line 2, replace:
```html
[class]="'app-layout el-theme-' + themeService.activeTheme().key + (sidebarCollapsed ? ' sidebar-collapsed' : '') + (isMobile ? ' mobile' : '')"
```
With:
```html
[class]="'app-layout el-theme-' + themeService.activeMode() + (sidebarCollapsed ? ' sidebar-collapsed' : '') + (isMobile ? ' mobile' : '')"
```

- [ ] **Step 2: Replace desktop sidebar footer swatches**

Find the desktop sidebar footer block (inside `@if (!isMobile)`):
```html
<div class="sidebar-footer">
  <span class="theme-label">Theme</span>
  <div class="theme-swatches">
    @for (theme of themeService.themes; track theme.key) {
      <button
        class="theme-swatch"
        [class.active]="themeService.activeTheme().key === theme.key"
        [style.background]="theme.swatchColor"
        [title]="theme.label"
        (click)="onThemeChange(theme)"
      ></button>
    }
  </div>
</div>
```

Replace with:
```html
<div class="sidebar-footer">
  <span class="theme-label">Accent</span>
  <div class="theme-swatches">
    @for (accent of themeService.accents; track accent.key) {
      <button
        class="theme-swatch"
        [class.active]="themeService.activeAccent() === accent.key"
        [style.background]="accent.color"
        [title]="accent.name"
        (click)="themeService.setAccent(accent.key)"
      ></button>
    }
  </div>
</div>
```

- [ ] **Step 3: Replace mobile drawer sidebar footer swatches**

Find the mobile drawer sidebar footer (inside `<p-drawer>`):
```html
<div class="sidebar-footer">
  <span class="theme-label">Theme</span>
  <div class="theme-swatches" style="margin-top:0.5rem">
    @for (theme of themeService.themes; track theme.key) {
      <button
        class="theme-swatch"
        [class.active]="themeService.activeTheme().key === theme.key"
        [style.background]="theme.swatchColor"
        [title]="theme.label"
        (click)="onThemeChange(theme)"
      ></button>
    }
  </div>
</div>
```

Replace with:
```html
<div class="sidebar-footer">
  <span class="theme-label">Accent</span>
  <div class="theme-swatches" style="margin-top:0.5rem">
    @for (accent of themeService.accents; track accent.key) {
      <button
        class="theme-swatch"
        [class.active]="themeService.activeAccent() === accent.key"
        [style.background]="accent.color"
        [title]="accent.name"
        (click)="themeService.setAccent(accent.key)"
      ></button>
    }
  </div>
</div>
```

- [ ] **Step 4: Remove `onThemeChange` from `layout.component.ts`**

In `src/app/layout/layout.component.ts`, delete these lines:
```typescript
onThemeChange(theme: any): void {
  this.themeService.setTheme(theme);
}
```

Also update `toggleMode()` to call the renamed method:
```typescript
toggleMode(): void {
  this.themeService.toggleMode();
}
```

Remove `initTheme()` call if `ThemeService` no longer requires it (it still has `initTheme()` as a no-op for backward compat — keep the call).

- [ ] **Step 5: Build and verify**
```bash
cd frontend/eliteleads-ui && npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: zero errors.

- [ ] **Step 6: Commit**
```bash
git add src/app/layout/layout.component.html src/app/layout/layout.component.ts
git commit -m "feat: replace sidebar theme swatches with accent colour picker"
```

---

## Task 6: Update SuperAdminLayoutComponent — swatches + mobile

**Files:**
- Modify: `src/app/layout/super-admin-layout/super-admin-layout.component.ts`
- Modify: `src/app/layout/super-admin-layout/super-admin-layout.component.html`
- Modify: `src/app/layout/super-admin-layout/super-admin-layout.component.scss`

- [ ] **Step 1: Rewrite the TypeScript**

`src/app/layout/super-admin-layout/super-admin-layout.component.ts`:
```typescript
import { Component, HostListener, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { ThemeService } from '../../core/services/theme.service';

@Component({
  selector: 'app-super-admin-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, ButtonModule, DrawerModule],
  templateUrl: './super-admin-layout.component.html',
  styleUrl: './super-admin-layout.component.scss'
})
export class SuperAdminLayoutComponent implements OnInit {
  mobileDrawerOpen = false;
  isMobile = false;

  constructor(public themeService: ThemeService) {}

  ngOnInit(): void {
    this.checkMobile();
  }

  @HostListener('window:resize')
  onResize(): void {
    this.checkMobile();
  }

  private checkMobile(): void {
    this.isMobile = window.innerWidth < 992;
    if (!this.isMobile) this.mobileDrawerOpen = false;
  }

  toggleMode(): void {
    this.themeService.toggleMode();
  }
}
```

- [ ] **Step 2: Rewrite the HTML**

`src/app/layout/super-admin-layout/super-admin-layout.component.html`:
```html
<div class="sa-shell">

  <!-- Desktop Sidebar -->
  @if (!isMobile) {
    <aside class="sa-sidebar">
      <div class="sa-sidebar-header">
        <div class="sa-logo">
          <span class="logo-icon"><i class="pi pi-bolt"></i></span>
          <div class="logo-labels">
            <span class="logo-name">EliteLeads</span>
            <span class="logo-badge">Super Admin</span>
          </div>
        </div>
      </div>

      <nav class="sa-nav">
        <a routerLink="/super-admin/overview" routerLinkActive="active" class="sa-nav-item">
          <i class="pi pi-chart-bar"></i><span>Platform Overview</span>
        </a>
        <a routerLink="/super-admin/agencies" routerLinkActive="active" class="sa-nav-item">
          <i class="pi pi-building"></i><span>Agencies</span>
        </a>
        <a routerLink="/super-admin/plans" routerLinkActive="active" class="sa-nav-item">
          <i class="pi pi-tag"></i><span>Subscription Plans</span>
        </a>
        <a routerLink="/super-admin/masking" routerLinkActive="active" class="sa-nav-item">
          <i class="pi pi-eye-slash"></i><span>Masking Config</span>
        </a>
        <a routerLink="/super-admin/marketplace" routerLinkActive="active" class="sa-nav-item">
          <i class="pi pi-shopping-cart"></i><span>Marketplace Config</span>
        </a>
      </nav>

      <div class="sa-sidebar-footer">
        <span class="theme-label">Accent</span>
        <div class="accent-swatches">
          @for (accent of themeService.accents; track accent.key) {
            <button
              class="accent-swatch"
              [class.active]="themeService.activeAccent() === accent.key"
              [style.background]="accent.color"
              [title]="accent.name"
              (click)="themeService.setAccent(accent.key)"
            ></button>
          }
        </div>
        <a routerLink="/insights/dashboard" class="sa-back-link">
          <i class="pi pi-arrow-left"></i><span>Back to App</span>
        </a>
      </div>
    </aside>
  }

  <!-- Mobile Header -->
  @if (isMobile) {
    <div class="sa-mobile-topbar">
      <button class="sa-hamburger" (click)="mobileDrawerOpen = true" aria-label="Open menu">
        <i class="pi pi-bars"></i>
      </button>
      <span class="sa-mobile-title">Super Admin</span>
      <button class="sa-mode-btn" (click)="toggleMode()" [title]="themeService.activeMode() === 'dark' ? 'Light mode' : 'Dark mode'">
        <i [class]="themeService.activeMode() === 'dark' ? 'pi pi-sun' : 'pi pi-moon'"></i>
      </button>
    </div>
  }

  <!-- Mobile Drawer -->
  <p-drawer [(visible)]="mobileDrawerOpen" position="left" [style]="{width:'260px'}">
    <ng-template pTemplate="header">
      <div class="sa-logo">
        <span class="logo-icon"><i class="pi pi-bolt"></i></span>
        <span class="logo-name">EliteLeads</span>
      </div>
    </ng-template>
    <nav class="sa-nav">
      <a routerLink="/super-admin/overview" routerLinkActive="active" class="sa-nav-item" (click)="mobileDrawerOpen=false">
        <i class="pi pi-chart-bar"></i><span>Platform Overview</span>
      </a>
      <a routerLink="/super-admin/agencies" routerLinkActive="active" class="sa-nav-item" (click)="mobileDrawerOpen=false">
        <i class="pi pi-building"></i><span>Agencies</span>
      </a>
      <a routerLink="/super-admin/plans" routerLinkActive="active" class="sa-nav-item" (click)="mobileDrawerOpen=false">
        <i class="pi pi-tag"></i><span>Subscription Plans</span>
      </a>
      <a routerLink="/super-admin/masking" routerLinkActive="active" class="sa-nav-item" (click)="mobileDrawerOpen=false">
        <i class="pi pi-eye-slash"></i><span>Masking Config</span>
      </a>
      <a routerLink="/super-admin/marketplace" routerLinkActive="active" class="sa-nav-item" (click)="mobileDrawerOpen=false">
        <i class="pi pi-shopping-cart"></i><span>Marketplace Config</span>
      </a>
    </nav>
    <div class="sa-drawer-footer">
      <span class="theme-label">Accent</span>
      <div class="accent-swatches">
        @for (accent of themeService.accents; track accent.key) {
          <button
            class="accent-swatch"
            [class.active]="themeService.activeAccent() === accent.key"
            [style.background]="accent.color"
            [title]="accent.name"
            (click)="themeService.setAccent(accent.key)"
          ></button>
        }
      </div>
    </div>
  </p-drawer>

  <!-- Main content -->
  <div class="sa-main">
    @if (!isMobile) {
      <div class="sa-topbar">
        <div></div>
        <button class="sa-mode-btn" (click)="toggleMode()" [title]="themeService.activeMode() === 'dark' ? 'Light mode' : 'Dark mode'">
          <i [class]="themeService.activeMode() === 'dark' ? 'pi pi-sun' : 'pi pi-moon'"></i>
        </button>
      </div>
    }
    <router-outlet />
  </div>
</div>
```

- [ ] **Step 3: Rewrite the SCSS — replace hardcoded `$sidebar-*` vars with `--el-*` tokens**

`src/app/layout/super-admin-layout/super-admin-layout.component.scss`:
```scss
.sa-shell {
  display: flex;
  min-height: 100vh;
  background: var(--el-content-bg);
}

// ── Desktop sidebar ───────────────────────────────────────────────────────
.sa-sidebar {
  width: 240px;
  flex-shrink: 0;
  background: var(--el-sidebar);
  border-right: 1px solid var(--el-sidebar-border);
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.sa-sidebar-header {
  height: 64px;
  display: flex;
  align-items: center;
  padding: 0 1rem;
  border-bottom: 1px solid var(--el-sidebar-border);
  flex-shrink: 0;
}

.sa-logo {
  display: flex;
  align-items: center;
  gap: 0.625rem;
  overflow: hidden;

  .logo-icon {
    width: 32px;
    height: 32px;
    background: linear-gradient(135deg, var(--primary-color), var(--secondary-color));
    border-radius: 7px;
    display: flex;
    align-items: center;
    justify-content: center;
    flex-shrink: 0;
    i { color: #fff; font-size: 1rem; }
  }

  .logo-labels { display: flex; flex-direction: column; }
  .logo-name   { font-size: .95rem; font-weight: 700; color: #fff; letter-spacing: -.02em; line-height: 1.2; }
  .logo-badge  { font-size: .65rem; font-weight: 600; color: var(--el-sidebar-active-text); text-transform: uppercase; letter-spacing: .07em; }
}

// ── Nav ───────────────────────────────────────────────────────────────────
.sa-nav {
  flex: 1;
  padding: 0.5rem;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 0;
}

.sa-nav-item {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.625rem 0.875rem;
  margin: 2px 0;
  border-radius: 8px;
  color: var(--el-sidebar-text);
  text-decoration: none;
  font-size: 0.875rem;
  font-weight: 500;
  transition: background 0.15s, color 0.15s;

  i { font-size: 0.9rem; width: 1.1rem; text-align: center; flex-shrink: 0; opacity: 0.75; }

  &:hover  { background: var(--el-sidebar-hover); color: rgba(255,255,255,0.95); i { opacity:1; } }
  &.active { background: var(--el-sidebar-active-bg); color: var(--el-sidebar-active-text); font-weight: 600; i { opacity:1; color: var(--el-sidebar-active-text); } }
}

// ── Sidebar footer ────────────────────────────────────────────────────────
.sa-sidebar-footer {
  padding: 0.875rem;
  border-top: 1px solid var(--el-sidebar-border);
  flex-shrink: 0;
  display: flex;
  flex-direction: column;
  gap: 0.625rem;
}

.theme-label {
  font-size: 0.7rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.07em;
  color: var(--el-sidebar-text);
  opacity: 0.5;
}

.accent-swatches {
  display: flex;
  gap: 5px;
  flex-wrap: wrap;
}

.accent-swatch {
  width: 18px;
  height: 18px;
  border-radius: 50%;
  border: 2px solid transparent;
  cursor: pointer;
  padding: 0;
  transition: transform 0.15s, border-color 0.15s;

  &:hover  { transform: scale(1.2); }
  &.active { border-color: rgba(255,255,255,0.9); transform: scale(1.15); }
}

.sa-back-link {
  display: flex;
  align-items: center;
  gap: 0.625rem;
  padding: 0.5rem 0.75rem;
  border-radius: 8px;
  color: var(--el-sidebar-text);
  text-decoration: none;
  font-size: 0.8125rem;
  font-weight: 500;
  transition: background 0.15s, color 0.15s;
  i { font-size: 0.8rem; }
  &:hover { background: var(--el-sidebar-hover); color: rgba(255,255,255,0.9); }
}

// ── Topbar (desktop) ──────────────────────────────────────────────────────
.sa-topbar {
  height: 48px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 1.5rem;
  background: var(--el-topbar);
  border-bottom: 1px solid var(--el-topbar-border);
  flex-shrink: 0;
}

.sa-mode-btn {
  width: 36px;
  height: 36px;
  border: 1px solid var(--el-topbar-border);
  border-radius: 8px;
  background: transparent;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--el-topbar-text);
  transition: all 0.2s;
  i { font-size: 1rem; }
  &:hover { background: var(--bg-tertiary); color: var(--primary-color); }
}

// ── Mobile topbar ─────────────────────────────────────────────────────────
.sa-mobile-topbar {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  z-index: 1000;
  height: 56px;
  background: var(--el-sidebar);
  border-bottom: 1px solid var(--el-sidebar-border);
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 1rem;
}

.sa-mobile-title {
  font-size: 1rem;
  font-weight: 700;
  color: #fff;
}

.sa-hamburger {
  width: 36px;
  height: 36px;
  background: rgba(255,255,255,0.1);
  border: none;
  border-radius: 8px;
  color: #fff;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  i { font-size: 1rem; }
}

// ── Drawer footer ─────────────────────────────────────────────────────────
.sa-drawer-footer {
  padding: 1rem;
  border-top: 1px solid var(--border-color);
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-top: auto;
}

// ── Main ──────────────────────────────────────────────────────────────────
.sa-main {
  flex: 1;
  overflow: auto;
  padding: 2rem;
  display: flex;
  flex-direction: column;

  @media (max-width: 992px) {
    padding: 1.25rem;
    padding-top: calc(56px + 1.25rem); // below mobile topbar
  }
}
```

- [ ] **Step 4: Build to verify**
```bash
cd frontend/eliteleads-ui && npx ng build --configuration=development 2>&1 | grep "ERROR"
```
Expected: zero errors.

- [ ] **Step 5: Commit**
```bash
git add src/app/layout/super-admin-layout/
git commit -m "feat: super admin layout — accent swatches, CSS tokens, mobile drawer"
```

---

## Task 7: Fix PublicHeaderComponent + global responsive styles

**Files:**
- Modify: `src/app/layout/public-layout/public-header/public-header.component.ts`
- Modify: `src/styles.scss`

- [ ] **Step 1: Update `PublicHeaderComponent` to use `toggleMode()`**

In `src/app/layout/public-layout/public-header/public-header.component.ts`, replace:
```typescript
toggleTheme(): void {
  this.themeService.toggleTheme();
}
```
With:
```typescript
toggleTheme(): void {
  this.themeService.toggleMode();
}
```
(Method name stays `toggleTheme` — the template calls this. Only the body changes to use the new API.)

- [ ] **Step 2: Add `.table-responsive` and fix `--el-content-bg` in `styles.scss`**

In `src/styles.scss`, the `body` already uses `var(--el-content-bg, #f0f4f8)`. With Task 1 done, this fallback is no longer needed but harmless. Add the responsive helper after the `.page-content` block:

```scss
// ── Responsive table wrapper ─────────────────────────────────────────────
.table-responsive {
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
  width: 100%;
}

// ── Mobile page padding ──────────────────────────────────────────────────
@media (max-width: 576px) {
  .page-content {
    padding: 0.75rem;
  }
}
```

- [ ] **Step 3: Commit**
```bash
git add src/app/layout/public-layout/public-header/public-header.component.ts src/styles.scss
git commit -m "fix: public header uses toggleMode(); add .table-responsive global helper"
```

---

## Task 8: Apply `.table-responsive` to data-heavy pages

**Files (wrap p-table in .table-responsive):**
- `src/app/features/leads/components/lead-list/lead-list.component.html`
- `src/app/features/super-admin/components/agency-list/agency-list.component.html`
- `src/app/features/super-admin/components/subscription-plans/subscription-plans.component.html`
- `src/app/features/super-admin/components/masking-config/masking-config.component.html`

- [ ] **Step 1: Wrap tables in each file**

For each file listed above, find the `<p-table` opening tag and wrap it:
```html
<div class="table-responsive">
  <p-table ...>
    ...
  </p-table>
</div>
```

- [ ] **Step 2: Commit**
```bash
git add src/app/features/
git commit -m "fix: wrap p-table in .table-responsive for mobile horizontal scroll"
```

---

## Task 9: Final build verification

- [ ] **Step 1: Angular build**
```bash
cd frontend/eliteleads-ui && npm run build -- --configuration=development 2>&1 | tail -5
```
Expected: `Application bundle generation complete.` — 0 errors.

- [ ] **Step 2: .NET build**
```bash
cd D:\Projects\EliteLeads && dotnet build EliteLeads.slnx 2>&1 | tail -5
```
Expected: `Build succeeded.` — 0 errors.

- [ ] **Step 3: Run EF migration**
```bash
dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```
Expected: `Done.`

- [ ] **Step 4: Final commit**
```bash
git add -A
git status
# Should show nothing to commit
```

---

## Self-Review

**Spec coverage check:**
- ✅ `--el-*` tokens defined → Task 1
- ✅ `[data-accent]` blocks for 6 accents + dark overrides → Task 1
- ✅ ThemeService rewrite with device pref, localStorage, server sync → Task 2
- ✅ Backend ThemePreferences entity + endpoint + migration → Task 3
- ✅ AuthService wires `loadFromServer` after login → Task 4
- ✅ LayoutComponent sidebar swatches updated → Task 5
- ✅ SuperAdmin accent swatches + mobile drawer → Task 6
- ✅ Public header toggleMode → Task 7
- ✅ `.table-responsive` global helper → Task 7 + Task 8
- ✅ Super admin mobile drawer with 56px topbar offset → Task 6

**Type consistency check:**
- `AccentKey` defined in Task 2, used in Task 5 and Task 6 via `themeService.accents` — ✅
- `themeService.activeAccent()` defined in Task 2, called in Tasks 5 and 6 — ✅
- `themeService.toggleMode()` defined in Task 2, called in Tasks 5, 6, 7 — ✅
- `UpdateUserPreferencesDto` defined in Task 3 Step 3, used in Task 3 Step 7 — ✅
- `UpdateThemePreferencesAsync` defined in Task 3 Step 4, implemented in Task 3 Step 5, called in Task 3 Step 7 — ✅
- `loadFromServer(pref)` defined in Task 2, called in Task 4 — ✅

**Placeholder scan:** No TBDs, TODOs, or vague steps found.
