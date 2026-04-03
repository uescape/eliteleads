import { Injectable, signal } from '@angular/core';
import { definePreset, usePreset } from '@primeng/themes';
import Aura from '@primeng/themes/aura';

export interface AppTheme {
  key: string;
  label: string;
  preset: ReturnType<typeof definePreset>;
  isDark: boolean;
  // Sidebar (custom HTML element, not a PrimeNG component)
  sidebar: string;
  sidebarText: string;
  sidebarHover: string;
  sidebarActiveBg: string;
  sidebarActiveText: string;
  sidebarBorder: string;
  // Topbar + content
  topbar: string;
  topbarBorder: string;
  contentBg: string;
  // Swatch color for the theme picker button
  swatchColor: string;
}

const OceanPreset = definePreset(Aura, {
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

const ForestPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{emerald.50}', 100: '{emerald.100}', 200: '{emerald.200}',
      300: '{emerald.300}', 400: '{emerald.400}', 500: '{emerald.500}',
      600: '{emerald.600}', 700: '{emerald.700}', 800: '{emerald.800}',
      900: '{emerald.900}', 950: '{emerald.950}',
    },
  },
});

const DuskPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{violet.50}', 100: '{violet.100}', 200: '{violet.200}',
      300: '{violet.300}', 400: '{violet.400}', 500: '{violet.500}',
      600: '{violet.600}', 700: '{violet.700}', 800: '{violet.800}',
      900: '{violet.900}', 950: '{violet.950}',
    },
  },
});

const THEMES: AppTheme[] = [
  {
    key: 'ocean',
    label: 'Ocean',
    preset: OceanPreset,
    isDark: false,
    sidebar: '#0d2137',
    sidebarText: 'rgba(255,255,255,0.85)',
    sidebarHover: 'rgba(255,255,255,0.08)',
    sidebarActiveBg: 'rgba(59,130,246,0.25)',
    sidebarActiveText: '#93c5fd',
    sidebarBorder: 'rgba(255,255,255,0.08)',
    topbar: '#ffffff',
    topbarBorder: '#e5e7eb',
    contentBg: '#f0f4f8',
    swatchColor: '#3b82f6',
  },
  {
    key: 'slate',
    label: 'Slate',
    preset: SlatePreset,
    isDark: false,
    sidebar: '#f0f2f7',
    sidebarText: '#1e293b',
    sidebarHover: 'rgba(99,102,241,0.08)',
    sidebarActiveBg: 'rgba(99,102,241,0.12)',
    sidebarActiveText: '#4338ca',
    sidebarBorder: '#e2e8f0',
    topbar: '#ffffff',
    topbarBorder: '#e5e7eb',
    contentBg: '#f9fafb',
    swatchColor: '#6366f1',
  },
  {
    key: 'forest',
    label: 'Forest',
    preset: ForestPreset,
    isDark: false,
    sidebar: '#05251a',
    sidebarText: 'rgba(255,255,255,0.85)',
    sidebarHover: 'rgba(255,255,255,0.08)',
    sidebarActiveBg: 'rgba(16,185,129,0.22)',
    sidebarActiveText: '#6ee7b7',
    sidebarBorder: 'rgba(255,255,255,0.08)',
    topbar: '#ffffff',
    topbarBorder: '#e5e7eb',
    contentBg: '#f0fdf8',
    swatchColor: '#10b981',
  },
  {
    key: 'dusk',
    label: 'Dusk',
    preset: DuskPreset,
    isDark: true,
    sidebar: '#150d26',
    sidebarText: 'rgba(255,255,255,0.85)',
    sidebarHover: 'rgba(255,255,255,0.06)',
    sidebarActiveBg: 'rgba(139,92,246,0.25)',
    sidebarActiveText: '#c4b5fd',
    sidebarBorder: 'rgba(255,255,255,0.08)',
    topbar: '#1a1030',
    topbarBorder: 'rgba(255,255,255,0.1)',
    contentBg: '#0e0b1a',
    swatchColor: '#8b5cf6',
  },
];

const STORAGE_KEY = 'eliteleads-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly themes = THEMES;
  readonly activeTheme = signal<AppTheme>(this.loadTheme());

  setTheme(theme: AppTheme): void {
    this.activeTheme.set(theme);
    localStorage.setItem(STORAGE_KEY, theme.key);
    this.applyTheme(theme);
  }

  initTheme(): void {
    this.applyTheme(this.activeTheme());
  }

  private loadTheme(): AppTheme {
    const key = localStorage.getItem(STORAGE_KEY);
    return THEMES.find((t) => t.key === key) ?? THEMES[0];
  }

  private applyTheme(theme: AppTheme): void {
    // Switch PrimeNG design tokens
    usePreset(theme.preset);

    // Toggle PrimeNG dark mode
    const html = document.documentElement;
    if (theme.isDark) {
      html.classList.add('dark-mode');
    } else {
      html.classList.remove('dark-mode');
    }

    // Sidebar + layout variables (custom HTML elements, not PrimeNG components)
    const s = html.style;
    s.setProperty('--el-sidebar', theme.sidebar);
    s.setProperty('--el-sidebar-text', theme.sidebarText);
    s.setProperty('--el-sidebar-hover', theme.sidebarHover);
    s.setProperty('--el-sidebar-active-bg', theme.sidebarActiveBg);
    s.setProperty('--el-sidebar-active-text', theme.sidebarActiveText);
    s.setProperty('--el-sidebar-border', theme.sidebarBorder);
    s.setProperty('--el-topbar', theme.topbar);
    s.setProperty('--el-topbar-border', theme.topbarBorder);
    s.setProperty('--el-content-bg', theme.contentBg);
  }
}
