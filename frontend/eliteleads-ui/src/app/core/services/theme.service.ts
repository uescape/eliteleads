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
