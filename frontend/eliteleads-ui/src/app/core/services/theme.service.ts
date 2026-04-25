import { Injectable, signal, Signal } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

export interface Theme {
  key: string;
  name: string;
  icon?: string;
  label?: string;
  swatchColor?: string;
}

@Injectable({
  providedIn: 'root'
})
export class ThemeService {
  private themeSubject = new BehaviorSubject<'light' | 'dark'>(this.getInitialTheme());
  public theme$: Observable<'light' | 'dark'> = this.themeSubject.asObservable();

  private modeSignal = signal<'light' | 'dark'>(this.getInitialTheme());
  private activeThemeSignal = signal<Theme>({ key: 'light', name: 'Light' });

  public themes: Theme[] = [
    { key: 'light', name: 'Light', icon: 'pi pi-sun', label: 'Light', swatchColor: '#ffffff' },
    { key: 'dark', name: 'Dark', icon: 'pi pi-moon', label: 'Dark', swatchColor: '#111827' },
  ];

  constructor() {
    this.initTheme();
  }

  initTheme(): void {
    const initialTheme = this.getInitialTheme();
    this.applyTheme(initialTheme);
    this.themeSubject.next(initialTheme);
    this.modeSignal.set(initialTheme);
    this.activeThemeSignal.set(
      this.themes.find(t => t.key === initialTheme) || this.themes[0]
    );
  }

  private getInitialTheme(): 'light' | 'dark' {
    const stored = localStorage.getItem('theme');
    if (stored === 'light' || stored === 'dark') {
      return stored;
    }
    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  }

  toggleTheme(): void {
    const newTheme = this.modeSignal() === 'dark' ? 'light' : 'dark';
    this.setTheme(newTheme);
  }

  toggleMode(): void {
    this.toggleTheme();
  }

  setTheme(theme: 'light' | 'dark'): void {
    this.themeSubject.next(theme);
    this.modeSignal.set(theme);
    this.activeThemeSignal.set(
      this.themes.find(t => t.key === theme) || this.themes[0]
    );
    localStorage.setItem('theme', theme);
    this.applyTheme(theme);
  }

  activeTheme(): Theme {
    return this.activeThemeSignal();
  }

  activeMode(): 'light' | 'dark' {
    return this.modeSignal();
  }

  private applyTheme(theme: 'light' | 'dark'): void {
    document.documentElement.setAttribute('data-theme', theme);
  }
}
