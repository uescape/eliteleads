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
