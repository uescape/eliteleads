# Theming Overhaul Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the 4-theme system with 5 professionally designed light/dark theme pairs, add a topbar mode toggle, and fix broken dark-mode token adoption across layout, dashboard, and global styles.

**Architecture:** The `AppTheme` interface expands to hold `light` and `dark` color sets plus `lightPreset`/`darkPreset`. `ThemeService` gains an `activeMode` signal and `toggleMode()` method. `localStorage` persists palette key (`eliteleads-theme`) and mode (`eliteleads-theme-mode`) separately. `applyTheme()` selects the correct `ThemeColors` set and PrimeNG preset based on the active mode.

**Tech Stack:** Angular 19, PrimeNG 18 (Aura preset, `definePreset`, `usePreset`), SCSS custom properties, `localStorage`.

---

## File Map

| File | Action | Responsibility |
|------|--------|---------------|
| `src/app/core/services/theme.service.ts` | Rewrite | Types, presets, 5 palettes, service signals + methods |
| `src/app/layout/layout.component.ts` | Modify | Add `toggleMode()` wrapper |
| `src/app/layout/layout.component.html` | Modify | Add sun/moon toggle button in topbar-right |
| `src/app/layout/layout.component.scss` | Modify | Mode toggle styles, fix swatch active state, topbar text token |
| `src/styles.scss` | Modify | Body text color, input bg global token adoption |
| `src/app/features/dashboard/components/dashboard/dashboard.component.scss` | Modify | Replace hardcoded colors with theme tokens |

> All paths are relative to `frontend/eliteleads-ui/`.

---

## Task 1: Rewrite `theme.service.ts`

**Files:**
- Rewrite: `src/app/core/services/theme.service.ts`

This replaces the entire file. The new file: defines `ThemeMode`, `ThemeColors`, and `AppTheme` types; defines one PrimeNG preset per palette; defines the 5 `AppTheme` objects; and rewrites `ThemeService` with `activeMode` signal and `toggleMode()`.

- [ ] **Step 1: Replace `theme.service.ts` with the following content**

```typescript
import { Injectable, signal } from '@angular/core';
import { definePreset, usePreset } from '@primeng/themes';
import Aura from '@primeng/themes/aura';

// ── Types ────────────────────────────────────────────────────────────────────

export type ThemeMode = 'light' | 'dark';

export interface ThemeColors {
  sidebar: string;
  sidebarText: string;
  sidebarHover: string;
  sidebarActiveBg: string;
  sidebarActiveText: string;
  sidebarBorder: string;
  topbar: string;
  topbarText: string;
  topbarBorder: string;
  contentBg: string;
  contentText: string;
  contentBorder: string;
  inputBg: string;
}

export interface AppTheme {
  key: string;
  label: string;
  defaultMode: ThemeMode;
  swatchColor: string;
  light: ThemeColors;
  dark: ThemeColors;
  lightPreset: ReturnType<typeof definePreset>;
  darkPreset: ReturnType<typeof definePreset>;
}

// ── PrimeNG Presets ──────────────────────────────────────────────────────────

const MidnightPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{blue.50}', 100: '{blue.100}', 200: '{blue.200}',
      300: '{blue.300}', 400: '{blue.400}', 500: '{blue.500}',
      600: '{blue.600}', 700: '{blue.700}', 800: '{blue.800}',
      900: '{blue.900}', 950: '{blue.950}',
    },
  },
});

const SlatePreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{indigo.50}', 100: '{indigo.100}', 200: '{indigo.200}',
      300: '{indigo.300}', 400: '{indigo.400}', 500: '{indigo.500}',
      600: '{indigo.600}', 700: '{indigo.700}', 800: '{indigo.800}',
      900: '{indigo.900}', 950: '{indigo.950}',
    },
  },
});

const EmeraldPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{emerald.50}', 100: '{emerald.100}', 200: '{emerald.200}',
      300: '{emerald.300}', 400: '{emerald.400}', 500: '{emerald.500}',
      600: '{emerald.600}', 700: '{emerald.700}', 800: '{emerald.800}',
      900: '{emerald.900}', 950: '{emerald.950}',
    },
  },
});

const VioletPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{violet.50}', 100: '{violet.100}', 200: '{violet.200}',
      300: '{violet.300}', 400: '{violet.400}', 500: '{violet.500}',
      600: '{violet.600}', 700: '{violet.700}', 800: '{violet.800}',
      900: '{violet.900}', 950: '{violet.950}',
    },
  },
});

const AmberPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{amber.50}', 100: '{amber.100}', 200: '{amber.200}',
      300: '{amber.300}', 400: '{amber.400}', 500: '{amber.500}',
      600: '{amber.600}', 700: '{amber.700}', 800: '{amber.800}',
      900: '{amber.900}', 950: '{amber.950}',
    },
  },
});

// ── Theme Palettes ───────────────────────────────────────────────────────────

const THEMES: AppTheme[] = [
  {
    key: 'midnight',
    label: 'Midnight',
    defaultMode: 'dark',
    swatchColor: '#60a5fa',
    lightPreset: MidnightPreset,
    darkPreset: MidnightPreset,
    light: {
      sidebar: '#1e3a5f',
      sidebarText: 'rgba(255,255,255,0.9)',
      sidebarHover: 'rgba(255,255,255,0.1)',
      sidebarActiveBg: 'rgba(96,165,250,0.22)',
      sidebarActiveText: '#93c5fd',
      sidebarBorder: 'rgba(255,255,255,0.12)',
      topbar: '#ffffff',
      topbarText: '#1e293b',
      topbarBorder: '#e2e8f0',
      contentBg: '#f0f4fb',
      contentText: '#1e293b',
      contentBorder: '#e2e8f0',
      inputBg: '#ffffff',
    },
    dark: {
      sidebar: '#0f1623',
      sidebarText: 'rgba(255,255,255,0.87)',
      sidebarHover: 'rgba(255,255,255,0.07)',
      sidebarActiveBg: 'rgba(96,165,250,0.18)',
      sidebarActiveText: '#93c5fd',
      sidebarBorder: 'rgba(255,255,255,0.08)',
      topbar: '#131c2e',
      topbarText: 'rgba(255,255,255,0.87)',
      topbarBorder: 'rgba(255,255,255,0.08)',
      contentBg: '#0b1120',
      contentText: 'rgba(255,255,255,0.87)',
      contentBorder: 'rgba(255,255,255,0.10)',
      inputBg: 'rgba(255,255,255,0.06)',
    },
  },
  {
    key: 'slate',
    label: 'Slate',
    defaultMode: 'light',
    swatchColor: '#818cf8',
    lightPreset: SlatePreset,
    darkPreset: SlatePreset,
    light: {
      sidebar: '#f1f5f9',
      sidebarText: '#1e293b',
      sidebarHover: 'rgba(99,102,241,0.08)',
      sidebarActiveBg: 'rgba(99,102,241,0.12)',
      sidebarActiveText: '#4338ca',
      sidebarBorder: '#e2e8f0',
      topbar: '#ffffff',
      topbarText: '#1e293b',
      topbarBorder: '#e2e8f0',
      contentBg: '#f8fafc',
      contentText: '#1e293b',
      contentBorder: '#e2e8f0',
      inputBg: '#ffffff',
    },
    dark: {
      sidebar: '#1e2433',
      sidebarText: 'rgba(255,255,255,0.87)',
      sidebarHover: 'rgba(99,102,241,0.12)',
      sidebarActiveBg: 'rgba(99,102,241,0.2)',
      sidebarActiveText: '#a5b4fc',
      sidebarBorder: 'rgba(255,255,255,0.08)',
      topbar: '#252d3d',
      topbarText: 'rgba(255,255,255,0.87)',
      topbarBorder: 'rgba(255,255,255,0.08)',
      contentBg: '#181e2c',
      contentText: 'rgba(255,255,255,0.87)',
      contentBorder: 'rgba(255,255,255,0.10)',
      inputBg: 'rgba(255,255,255,0.06)',
    },
  },
  {
    key: 'emerald',
    label: 'Emerald',
    defaultMode: 'light',
    swatchColor: '#34d399',
    lightPreset: EmeraldPreset,
    darkPreset: EmeraldPreset,
    light: {
      sidebar: '#064e3b',
      sidebarText: 'rgba(255,255,255,0.9)',
      sidebarHover: 'rgba(255,255,255,0.08)',
      sidebarActiveBg: 'rgba(52,211,153,0.22)',
      sidebarActiveText: '#6ee7b7',
      sidebarBorder: 'rgba(255,255,255,0.1)',
      topbar: '#ffffff',
      topbarText: '#1e293b',
      topbarBorder: '#e2e8f0',
      contentBg: '#f0fdf6',
      contentText: '#1e293b',
      contentBorder: '#d1fae5',
      inputBg: '#ffffff',
    },
    dark: {
      sidebar: '#052e1c',
      sidebarText: 'rgba(255,255,255,0.87)',
      sidebarHover: 'rgba(255,255,255,0.07)',
      sidebarActiveBg: 'rgba(52,211,153,0.15)',
      sidebarActiveText: '#6ee7b7',
      sidebarBorder: 'rgba(255,255,255,0.08)',
      topbar: '#071f14',
      topbarText: 'rgba(255,255,255,0.87)',
      topbarBorder: 'rgba(255,255,255,0.08)',
      contentBg: '#040f0a',
      contentText: 'rgba(255,255,255,0.87)',
      contentBorder: 'rgba(255,255,255,0.10)',
      inputBg: 'rgba(255,255,255,0.06)',
    },
  },
  {
    key: 'violet',
    label: 'Violet',
    defaultMode: 'dark',
    swatchColor: '#a78bfa',
    lightPreset: VioletPreset,
    darkPreset: VioletPreset,
    light: {
      sidebar: '#4c1d95',
      sidebarText: 'rgba(255,255,255,0.9)',
      sidebarHover: 'rgba(255,255,255,0.08)',
      sidebarActiveBg: 'rgba(167,139,250,0.22)',
      sidebarActiveText: '#ddd6fe',
      sidebarBorder: 'rgba(255,255,255,0.12)',
      topbar: '#ffffff',
      topbarText: '#1e293b',
      topbarBorder: '#e2e8f0',
      contentBg: '#f5f3ff',
      contentText: '#1e293b',
      contentBorder: '#ede9fe',
      inputBg: '#ffffff',
    },
    dark: {
      sidebar: '#1a1035',
      sidebarText: 'rgba(255,255,255,0.87)',
      sidebarHover: 'rgba(139,92,246,0.12)',
      sidebarActiveBg: 'rgba(139,92,246,0.22)',
      sidebarActiveText: '#c4b5fd',
      sidebarBorder: 'rgba(255,255,255,0.08)',
      topbar: '#201540',
      topbarText: 'rgba(255,255,255,0.87)',
      topbarBorder: 'rgba(255,255,255,0.08)',
      contentBg: '#120b28',
      contentText: 'rgba(255,255,255,0.87)',
      contentBorder: 'rgba(255,255,255,0.10)',
      inputBg: 'rgba(255,255,255,0.06)',
    },
  },
  {
    key: 'amber',
    label: 'Amber',
    defaultMode: 'light',
    swatchColor: '#fbbf24',
    lightPreset: AmberPreset,
    darkPreset: AmberPreset,
    light: {
      sidebar: '#1c1410',
      sidebarText: 'rgba(255,255,255,0.9)',
      sidebarHover: 'rgba(255,255,255,0.08)',
      sidebarActiveBg: 'rgba(251,191,36,0.22)',
      sidebarActiveText: '#fde68a',
      sidebarBorder: 'rgba(255,255,255,0.1)',
      topbar: '#ffffff',
      topbarText: '#1e293b',
      topbarBorder: '#e2e8f0',
      contentBg: '#fffbf0',
      contentText: '#1e293b',
      contentBorder: '#fef3c7',
      inputBg: '#ffffff',
    },
    dark: {
      sidebar: '#1a1200',
      sidebarText: 'rgba(255,255,255,0.87)',
      sidebarHover: 'rgba(251,191,36,0.1)',
      sidebarActiveBg: 'rgba(251,191,36,0.18)',
      sidebarActiveText: '#fde68a',
      sidebarBorder: 'rgba(255,255,255,0.08)',
      topbar: '#211800',
      topbarText: 'rgba(255,255,255,0.87)',
      topbarBorder: 'rgba(255,255,255,0.08)',
      contentBg: '#110c00',
      contentText: 'rgba(255,255,255,0.87)',
      contentBorder: 'rgba(255,255,255,0.10)',
      inputBg: 'rgba(255,255,255,0.06)',
    },
  },
];

// ── Storage Keys ─────────────────────────────────────────────────────────────

const STORAGE_KEY_THEME = 'eliteleads-theme';
const STORAGE_KEY_MODE  = 'eliteleads-theme-mode';

// ── Service ──────────────────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly themes = THEMES;
  readonly activeTheme = signal<AppTheme>(this.loadTheme());
  readonly activeMode  = signal<ThemeMode>(this.loadMode());

  /** Apply saved theme + mode on app start. Called from LayoutComponent.ngOnInit(). */
  initTheme(): void {
    this.applyTheme(this.activeTheme(), this.activeMode());
  }

  /** Sidebar swatch clicked — change palette, keep current mode. */
  setTheme(theme: AppTheme): void {
    this.activeTheme.set(theme);
    localStorage.setItem(STORAGE_KEY_THEME, theme.key);
    this.applyTheme(theme, this.activeMode());
  }

  /** Topbar toggle clicked — flip mode, keep current palette. */
  toggleMode(): void {
    const next: ThemeMode = this.activeMode() === 'dark' ? 'light' : 'dark';
    this.activeMode.set(next);
    localStorage.setItem(STORAGE_KEY_MODE, next);
    this.applyTheme(this.activeTheme(), next);
  }

  private loadTheme(): AppTheme {
    const key = localStorage.getItem(STORAGE_KEY_THEME);
    return THEMES.find(t => t.key === key) ?? THEMES[0];
  }

  private loadMode(): ThemeMode {
    const saved = localStorage.getItem(STORAGE_KEY_MODE) as ThemeMode | null;
    if (saved === 'light' || saved === 'dark') return saved;
    return this.loadTheme().defaultMode;
  }

  private applyTheme(theme: AppTheme, mode: ThemeMode): void {
    const colors = mode === 'dark' ? theme.dark : theme.light;

    // Switch PrimeNG design tokens
    usePreset(mode === 'dark' ? theme.darkPreset : theme.lightPreset);

    // Toggle PrimeNG dark mode
    const html = document.documentElement;
    if (mode === 'dark') {
      html.classList.add('dark-mode');
    } else {
      html.classList.remove('dark-mode');
    }

    // Set all layout CSS custom properties
    const s = html.style;
    s.setProperty('--el-sidebar',              colors.sidebar);
    s.setProperty('--el-sidebar-text',         colors.sidebarText);
    s.setProperty('--el-sidebar-hover',        colors.sidebarHover);
    s.setProperty('--el-sidebar-active-bg',    colors.sidebarActiveBg);
    s.setProperty('--el-sidebar-active-text',  colors.sidebarActiveText);
    s.setProperty('--el-sidebar-border',       colors.sidebarBorder);
    s.setProperty('--el-topbar',               colors.topbar);
    s.setProperty('--el-topbar-text',          colors.topbarText);
    s.setProperty('--el-topbar-border',        colors.topbarBorder);
    s.setProperty('--el-content-bg',           colors.contentBg);
    s.setProperty('--el-content-text',         colors.contentText);
    s.setProperty('--el-content-border',       colors.contentBorder);
    s.setProperty('--el-input-bg',             colors.inputBg);
  }
}
```

- [ ] **Step 2: Verify TypeScript compiles — run build check**

```bash
cd frontend/eliteleads-ui
npx ng build --configuration development 2>&1 | head -40
```

Expected: no errors. If you see "Property X does not exist on type AppTheme", verify the interface matches the THEMES array exactly.

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/services/theme.service.ts
git commit -m "feat: overhaul theme service with 5 palettes and activeMode signal"
```

---

## Task 2: Update `layout.component.ts`

**Files:**
- Modify: `src/app/layout/layout.component.ts`

Add a `toggleMode()` method that delegates to `ThemeService`. Also import `ThemeMode` so the template can read `activeMode()`.

- [ ] **Step 1: Add `toggleMode()` to `LayoutComponent`**

Add this method after `onThemeChange()` (around line 94):

```typescript
toggleMode(): void {
  this.themeService.toggleMode();
}
```

No imports need changing — `ThemeService` is already injected.

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.ts
git commit -m "feat: add toggleMode() to LayoutComponent"
```

---

## Task 3: Update `layout.component.html`

**Files:**
- Modify: `src/app/layout/layout.component.html`

Add a sun/moon toggle button to the `topbar-right` div, left of the profile trigger button.

- [ ] **Step 1: Add mode toggle button in topbar-right**

Replace the `<div class="topbar-right">` block (lines 108–117) with:

```html
<div class="topbar-right">
  <p-button
    [icon]="themeService.activeMode() === 'dark' ? 'pi pi-sun' : 'pi pi-moon'"
    [rounded]="true"
    [text]="true"
    (onClick)="toggleMode()"
    styleClass="mode-toggle-btn"
    [pTooltip]="themeService.activeMode() === 'dark' ? 'Switch to Light' : 'Switch to Dark'"
    tooltipPosition="bottom"
  />
  <button class="profile-trigger-btn" (click)="profileMenu.toggle($event)">
    <span class="profile-avatar">{{ getUserInitials() }}</span>
    @if (!isMobile && currentUser) {
      <span class="user-name">{{ currentUser.fullName }}</span>
    }
    <i class="pi pi-chevron-down profile-chevron"></i>
  </button>
  <p-menu #profileMenu [model]="profileMenuItems" [popup]="true" appendTo="body" />
</div>
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.html
git commit -m "feat: add dark/light mode toggle button to topbar"
```

---

## Task 4: Update `layout.component.scss`

**Files:**
- Modify: `src/app/layout/layout.component.scss`

Three changes:
1. Add `.mode-toggle-btn` styles using `--el-topbar-text`
2. Update `.profile-trigger-btn:hover` to use topbar-aware token
3. Replace the `.theme-swatch.active` and `:host-context(.el-theme-slate)` rules with a unified approach (active state uses a white ring — works on all dark sidebars; Slate swatch gets its ring set via inline style in a future enhancement, or we simply make the ring always white/semi-transparent which is fine since all light-sidebar themes still have a swatch swatch that contrasts)

- [ ] **Step 1: Add mode toggle button styles**

After the `.profile-chevron` rule (around line 252), add:

```scss
// ── Mode toggle ─────────────────────────────────────────────────────────────
:host ::ng-deep .mode-toggle-btn.p-button {
  color: var(--el-topbar-text, #1e293b) !important;

  &:hover {
    background: rgba(128, 128, 128, 0.1) !important;
  }
}
```

- [ ] **Step 2: Fix `.profile-trigger-btn:hover` to use topbar token**

Replace the existing hover rule inside `.profile-trigger-btn`:

```scss
// old:
&:hover {
  background: var(--p-surface-100, #f3f4f6);
}

// new:
&:hover {
  background: rgba(128, 128, 128, 0.1);
}
```

- [ ] **Step 3: Fix `.user-name` color to use topbar token**

Replace:
```scss
.user-name {
  font-size: 0.9rem;
  font-weight: 600;
  color: var(--p-text-color, #1f2937);
}
```

With:
```scss
.user-name {
  font-size: 0.9rem;
  font-weight: 600;
  color: var(--el-topbar-text, #1e293b);
}
```

- [ ] **Step 4: Fix `.profile-chevron` to use topbar token**

Replace:
```scss
.profile-chevron {
  font-size: 0.75rem;
  color: var(--p-text-muted-color, #6b7280);
}
```

With:
```scss
.profile-chevron {
  font-size: 0.75rem;
  color: var(--el-topbar-text, #1e293b);
  opacity: 0.5;
}
```

- [ ] **Step 5: Remove Slate-specific swatch hack and unify active state**

Remove the block at the bottom of the file:
```scss
// DELETE this entire block:
:host-context(.el-theme-slate) .theme-swatch.active {
  border-color: #6366f1;
  box-shadow: 0 0 0 2px rgba(99, 102, 241, 0.3);
}
```

Update the `.theme-swatch.active` rule to use a neutral ring that works on all backgrounds:
```scss
&.active {
  border-color: rgba(255, 255, 255, 0.95);
  transform: scale(1.15);
  box-shadow: 0 0 0 2px rgba(0, 0, 0, 0.25);
}
```

The `box-shadow` dark ring makes the white border visible even on light sidebar backgrounds (Slate light mode).

- [ ] **Step 6: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.scss
git commit -m "fix: layout styles — mode toggle, topbar tokens, unified swatch active state"
```

---

## Task 5: Update `styles.scss`

**Files:**
- Modify: `src/app/../styles.scss` → `src/styles.scss`

Add `color` to the `body` rule and add a global input background rule.

- [ ] **Step 1: Add body text color**

Replace the existing `body` rule:
```scss
// old:
body {
  font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  font-size: 14px;
  line-height: 1.5;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

// new:
body {
  font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  font-size: 14px;
  line-height: 1.5;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
  color: var(--el-content-text, #1e293b);
}
```

- [ ] **Step 2: Add global input background adoption**

After the `body .p-component` rule (around line 29), add:

```scss
// Inputs adapt background in dark mode
.p-inputtext,
.p-textarea,
.p-select .p-select-label {
  background: var(--el-input-bg, #ffffff) !important;
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/styles.scss
git commit -m "fix: body text color and input bg adopt theme tokens"
```

---

## Task 6: Update `dashboard.component.scss`

**Files:**
- Modify: `src/app/features/dashboard/components/dashboard/dashboard.component.scss`

Replace hardcoded color values with theme-aware tokens.

- [ ] **Step 1: Fix dashboard loading text color**

Replace:
```scss
.dashboard-loading {
  padding: 4rem;
  text-align: center;
  font-size: 1.125rem;
  color: var(--text-color-secondary, #6b7280);
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 300px;
}
```

With:
```scss
.dashboard-loading {
  padding: 4rem;
  text-align: center;
  font-size: 1.125rem;
  color: var(--p-text-muted-color);
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 300px;
}
```

- [ ] **Step 2: Fix card gradient to use PrimeNG primary token**

Replace the `::before` gradient in `.summary-card`:
```scss
// old:
background: linear-gradient(90deg, var(--el-primary, #2563eb) 0%, color-mix(in srgb, var(--el-primary, #2563eb) 70%, white) 100%);

// new:
background: linear-gradient(90deg, var(--p-primary-500) 0%, color-mix(in srgb, var(--p-primary-500) 70%, white) 100%);
```

- [ ] **Step 3: Fix card icon gradient to use PrimeNG primary token**

Replace in `.card-icon`:
```scss
// old:
color: var(--el-primary, #2563eb);
background: linear-gradient(135deg, var(--el-primary, #2563eb) 0%, color-mix(in srgb, var(--el-primary, #2563eb) 80%, black) 100%);

// new:
color: var(--p-primary-500);
background: linear-gradient(135deg, var(--p-primary-500) 0%, color-mix(in srgb, var(--p-primary-500) 80%, black) 100%);
```

- [ ] **Step 4: Fix card value text color**

Replace in `.card-value`:
```scss
// old:
color: var(--text-color, #1f2937);

// new:
color: var(--el-content-text);
```

- [ ] **Step 5: Fix card label text color**

Replace in `.card-label`:
```scss
// old:
color: var(--text-color-secondary, #6b7280);

// new:
color: var(--p-text-muted-color);
```

- [ ] **Step 6: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/dashboard/components/dashboard/dashboard.component.scss
git commit -m "fix: dashboard uses theme tokens instead of hardcoded colors"
```

---

## Task 7: Build Verification & Smoke Test

**Files:** None modified.

- [ ] **Step 1: Run production build**

```bash
cd frontend/eliteleads-ui
npx ng build 2>&1 | tail -20
```

Expected: `Build at: ... - Hash: ... - Time: ...ms` with 0 errors. Fix any TypeScript errors before proceeding.

- [ ] **Step 2: Serve and smoke test**

```bash
npx ng serve
```

Open `http://localhost:4200`. Verify:

1. App loads with **Midnight** theme in **dark mode** (deep navy sidebar, dark content area)
2. Click the **moon/sun icon** in the topbar → switches to Midnight light (blue sidebar, white topbar, light content)
3. Click again → switches back to dark
4. Click each of the 5 sidebar swatches → palette changes, mode stays the same
5. Hard refresh → same theme and mode reload from `localStorage`
6. Open DevTools → Application → Local Storage → confirm `eliteleads-theme` and `eliteleads-theme-mode` are set
7. In dark mode: check that text on dashboard cards is visible, table borders are visible, form inputs have a distinguishable background
8. In Slate light mode: check that the active swatch has a visible ring (white border + dark shadow)

- [ ] **Step 3: Final commit**

```bash
git add .
git commit -m "chore: verify theming overhaul build and smoke test passing"
```

---

## Self-Review

**Spec coverage:**
- ✅ 5 theme palettes with light + dark variants — Task 1
- ✅ `ThemeMode`, `ThemeColors`, `AppTheme` types — Task 1
- ✅ `activeMode` signal — Task 1
- ✅ `toggleMode()` in service — Task 1
- ✅ `toggleMode()` in layout component — Task 2
- ✅ Topbar sun/moon button — Task 3
- ✅ `--el-topbar-text` adoption, swatch active state fix — Task 4
- ✅ Body text color, input bg global token — Task 5
- ✅ Dashboard hardcoded colors replaced — Task 6
- ✅ `localStorage` persistence for both palette + mode — Task 1 (`STORAGE_KEY_MODE`)
- ✅ `defaultMode` fallback on first visit — Task 1 (`loadMode()`)

**Placeholder scan:** All steps contain complete code. No TBDs.

**Type consistency:**
- `ThemeMode` used as `'light' | 'dark'` consistently across `AppTheme.defaultMode`, `activeMode` signal, `toggleMode()`, `loadMode()`, `applyTheme()`
- `ThemeColors` fields match the `setProperty` calls in `applyTheme()` exactly
- `AppTheme.key` values (`'midnight'`, `'slate'`, `'emerald'`, `'violet'`, `'amber'`) used consistently in `THEMES` array and `loadTheme()`
