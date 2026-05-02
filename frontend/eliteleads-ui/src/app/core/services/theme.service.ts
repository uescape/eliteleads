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

  // ── Validators ─────────────────────────────────────────────────────────
  private readonly VALID_ACCENTS: AccentKey[] = ['blue', 'purple', 'green', 'orange', 'rose', 'teal'];
  private readonly VALID_MODES:   ModeKey[]   = ['light', 'dark'];

  private isValidAccent(v: string): v is AccentKey { return (this.VALID_ACCENTS as string[]).includes(v); }
  private isValidMode(v: string):   v is ModeKey   { return (this.VALID_MODES as string[]).includes(v); }

  // ── Initial state ──────────────────────────────────────────────────────
  private readonly _initialStored = this.readStored();
  private readonly _initialMode   = this._initialStored?.mode ?? this.detectDeviceMode();
  private readonly _initialAccent = this._initialStored?.accent ?? ('blue' as AccentKey);

  /** Kept for backward compat — PublicHeaderComponent subscribes to this */
  private modeSubject = new BehaviorSubject<ModeKey>(this._initialMode);
  public  theme$: Observable<ModeKey> = this.modeSubject.asObservable();

  private modeSignal   = signal<ModeKey>(this._initialMode);
  private accentSignal = signal<AccentKey>(this._initialAccent);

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
    const [accent, mode] = pref.split('-');
    if (!this.isValidAccent(accent) || !this.isValidMode(mode)) return;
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

  private detectDeviceMode(): ModeKey {
    if (typeof window !== 'undefined' &&
        window.matchMedia?.('(prefers-color-scheme: dark)').matches) {
      return 'dark';
    }
    return 'light';
  }

  private resolveInitialMode(): ModeKey {
    return this._initialMode;
  }

  private resolveInitialAccent(): AccentKey {
    return this._initialAccent;
  }

  private readStored(): { accent: AccentKey; mode: ModeKey } | null {
    try {
      const raw = localStorage.getItem('el-theme');
      if (!raw) return null;
      const [accent, mode] = raw.split('-');
      if (!this.isValidAccent(accent) || !this.isValidMode(mode)) return null;
      return { accent, mode };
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
    ).subscribe({ error: (err) => console.warn('[ThemeService] Preference sync failed:', err) });
  }
}
