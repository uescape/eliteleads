import { Injectable, signal } from '@angular/core';

export interface AppTheme {
  key: string;
  label: string;
  sidebar: string;
  sidebarText: string;
  sidebarActive: string;
  primary: string;
  topbar: string;
  contentBg: string;
}

const THEMES: AppTheme[] = [
  {
    key: 'blue',
    label: 'Ocean Blue',
    sidebar: '#1e293b',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#3B82F6',
    topbar: '#ffffff',
    contentBg: '#f8fafc'
  },
  {
    key: 'indigo',
    label: 'Indigo Night',
    sidebar: '#1e1b4b',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#6366F1',
    topbar: '#ffffff',
    contentBg: '#f5f3ff'
  },
  {
    key: 'emerald',
    label: 'Emerald',
    sidebar: '#064e3b',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#10B981',
    topbar: '#ffffff',
    contentBg: '#f0fdf4'
  },
  {
    key: 'rose',
    label: 'Rose',
    sidebar: '#4c0519',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#F43F5E',
    topbar: '#ffffff',
    contentBg: '#fff1f2'
  },
  {
    key: 'amber',
    label: 'Amber',
    sidebar: '#451a03',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#F59E0B',
    topbar: '#ffffff',
    contentBg: '#fffbeb'
  },
  {
    key: 'dark',
    label: 'Dark Mode',
    sidebar: '#111827',
    sidebarText: 'rgba(255,255,255,0.7)',
    sidebarActive: 'rgba(255,255,255,0.15)',
    primary: '#60A5FA',
    topbar: '#1f2937',
    contentBg: '#111827'
  }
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
    return THEMES.find(t => t.key === key) || THEMES[0];
  }

  private applyTheme(theme: AppTheme): void {
    const root = document.documentElement;
    root.style.setProperty('--el-sidebar-bg', theme.sidebar);
    root.style.setProperty('--el-sidebar-text', theme.sidebarText);
    root.style.setProperty('--el-sidebar-active', theme.sidebarActive);
    root.style.setProperty('--el-primary', theme.primary);
    root.style.setProperty('--el-topbar-bg', theme.topbar);
    root.style.setProperty('--el-content-bg', theme.contentBg);

    // Toggle dark class for PrimeNG
    if (theme.key === 'dark') {
      root.classList.add('dark-mode');
    } else {
      root.classList.remove('dark-mode');
    }
  }
}
