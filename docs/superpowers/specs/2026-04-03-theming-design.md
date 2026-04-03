# Theming Overhaul Design — EliteLeads UI

**Date:** 2026-04-03  
**Status:** Approved  
**Scope:** `frontend/eliteleads-ui`

---

## Goal

Replace the current 4-theme system (3 light, 1 dark) with 5 professionally designed theme pairs — each with a light and dark variant — following a Modern SaaS aesthetic. Fix broken dark-mode text/border visibility. Add a topbar dark/light mode toggle. Persist both palette choice and mode independently via `localStorage`.

---

## Decisions

| Question | Decision |
|----------|----------|
| Theme structure | 5 named palettes, each with light + dark variant |
| Visual style | Modern SaaS (Linear/Notion/Vercel aesthetic) |
| Dark/light toggle location | Topbar (sun/moon icon, left of profile menu) |
| Theme swatch location | Sidebar footer (unchanged) |
| Persistence | `eliteleads-theme` (palette key) + `eliteleads-theme-mode` (light\|dark) in `localStorage` |
| Mode on first visit | Falls back to `theme.defaultMode` |
| Architecture approach | Extend existing `AppTheme` model (Option A) |

---

## Data Model

### New types in `theme.service.ts`

```ts
export type ThemeMode = 'light' | 'dark';

export interface ThemeColors {
  sidebar: string;
  sidebarText: string;
  sidebarHover: string;
  sidebarActiveBg: string;
  sidebarActiveText: string;
  sidebarBorder: string;
  topbar: string;
  topbarText: string;       // NEW
  topbarBorder: string;
  contentBg: string;
  contentText: string;      // NEW
  contentBorder: string;    // NEW
  inputBg: string;          // NEW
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
```

### New tokens (vs current)

| Token | Purpose | Dark value | Light value |
|-------|---------|-----------|-------------|
| `--el-topbar-text` | Topbar icon/text color | `rgba(255,255,255,0.87)` | `#1e293b` |
| `--el-content-text` | Body/page text | `rgba(255,255,255,0.87)` | `#1e293b` |
| `--el-content-border` | Card/table borders | `rgba(255,255,255,0.10)` | `#e2e8f0` |
| `--el-input-bg` | Form input backgrounds | `rgba(255,255,255,0.06)` | `#ffffff` |

---

## The 5 Theme Palettes

| Theme | Default Mode | Light sidebar | Dark sidebar | Primary (light) | Primary (dark) |
|-------|-------------|--------------|-------------|-----------------|----------------|
| **Midnight** | Dark | `#1e3a5f` | `#0f1623` | Blue 600 | Blue 400 |
| **Slate** | Light | `#f1f5f9` | `#1e2433` | Indigo 600 | Indigo 400 |
| **Emerald** | Light | `#064e3b` | `#052e1c` | Emerald 600 | Emerald 400 |
| **Violet** | Dark | `#4c1d95` | `#1a1035` | Violet 600 | Violet 400 |
| **Amber** | Light | `#1c1410` | `#1a1200` | Amber 600 | Amber 400 |

Content backgrounds, topbars, and border tokens follow consistent patterns per mode (not per palette) for visual coherence.

---

## ThemeService Changes

```ts
@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly themes = THEMES;
  readonly activeTheme = signal<AppTheme>(this.loadTheme());
  readonly activeMode = signal<ThemeMode>(this.loadMode());

  initTheme(): void {
    this.applyTheme(this.activeTheme(), this.activeMode());
  }

  setTheme(theme: AppTheme): void {
    this.activeTheme.set(theme);
    localStorage.setItem('eliteleads-theme', theme.key);
    this.applyTheme(theme, this.activeMode());
  }

  toggleMode(): void {
    const next = this.activeMode() === 'dark' ? 'light' : 'dark';
    this.activeMode.set(next);
    localStorage.setItem('eliteleads-theme-mode', next);
    this.applyTheme(this.activeTheme(), next);
  }

  private loadTheme(): AppTheme {
    const key = localStorage.getItem('eliteleads-theme');
    return THEMES.find(t => t.key === key) ?? THEMES[0];
  }

  private loadMode(): ThemeMode {
    const saved = localStorage.getItem('eliteleads-theme-mode') as ThemeMode | null;
    return saved ?? this.loadTheme().defaultMode;
  }

  private applyTheme(theme: AppTheme, mode: ThemeMode): void {
    const colors = mode === 'dark' ? theme.dark : theme.light;
    usePreset(mode === 'dark' ? theme.darkPreset : theme.lightPreset);
    const html = document.documentElement;
    mode === 'dark'
      ? html.classList.add('dark-mode')
      : html.classList.remove('dark-mode');
    // set all --el-* custom properties from colors object
  }
}
```

---

## Layout Changes

### `layout.component.html` — topbar-right

Add a sun/moon toggle button to the left of the profile menu:

```html
<p-button
  [icon]="themeService.activeMode() === 'dark' ? 'pi pi-sun' : 'pi pi-moon'"
  [rounded]="true"
  [text]="true"
  (onClick)="toggleMode()"
  styleClass="mode-toggle-btn"
  [pTooltip]="themeService.activeMode() === 'dark' ? 'Switch to Light' : 'Switch to Dark'"
/>
```

### `layout.component.ts`

Add:
```ts
toggleMode(): void {
  this.themeService.toggleMode();
}
```

### `layout.component.scss`

- Mode toggle button uses `--el-topbar-text` for icon color
- Swatch active state: remove the `host-context(.el-theme-slate)` special case; all active swatches use a neutral `box-shadow` ring that works on any background
- Profile trigger hover uses `--el-topbar-text` at low opacity instead of hardcoded `p-surface-100`

---

## Global Styles — `styles.scss`

```scss
body {
  color: var(--el-content-text, #1e293b);
}

.p-inputtext,
.p-select,
textarea {
  background: var(--el-input-bg, #ffffff) !important;
}
```

Card and table border adoption deferred to PrimeNG token override in the dark preset configuration (via `colorScheme.dark.surface` tokens) rather than `!important` overrides in global SCSS, to avoid specificity conflicts.

---

## Dashboard — `dashboard.component.scss`

| Replace | With |
|---------|------|
| `color: #1f2937` | `color: var(--el-content-text)` |
| `color: #6b7280` | `color: var(--p-text-muted-color)` |
| `var(--el-primary, #2563eb)` | `var(--p-primary-500)` |
| Trend colors `#16a34a` / `#dc2626` | Kept as semantic green/red (not theme-dependent) |

---

## Out of Scope

- NgRx or other state management changes
- Per-user theme preferences saved to the backend/database
- Custom theme builder UI
- Any backend changes

---

## Files Changed

| File | Change |
|------|--------|
| `theme.service.ts` | New interface, 5 palettes, `activeMode` signal, `toggleMode()` |
| `app.config.ts` | No change |
| `layout.component.html` | Add mode toggle button in topbar |
| `layout.component.ts` | Add `toggleMode()` method |
| `layout.component.scss` | Fix swatch active state, `--el-topbar-text` adoption, mode toggle style |
| `styles.scss` | Body text color, input bg token |
| `dashboard.component.scss` | Replace hardcoded colors with theme tokens |
