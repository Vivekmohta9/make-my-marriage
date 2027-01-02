import { DOCUMENT } from '@angular/common';
import { computed, inject, Injectable, signal } from '@angular/core';

export type ThemePreference = 'light' | 'dark' | 'system';
const preferenceKey = 'mmm.theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly media = this.document.defaultView?.matchMedia('(prefers-color-scheme: dark)');
  private readonly systemPrefersDark = signal(this.media?.matches ?? false);
  readonly preference = signal<ThemePreference>(this.readPreference());
  readonly resolvedTheme = computed<'light' | 'dark'>(() => {
    const preference = this.preference();
    return preference === 'system' ? (this.systemPrefersDark() ? 'dark' : 'light') : preference;
  });
  private initialized = false;

  initialize(): void {
    if (this.initialized) return;
    this.initialized = true;
    this.apply(this.resolvedTheme());
    this.media?.addEventListener('change', this.onSystemThemeChange);
  }

  setPreference(preference: ThemePreference): void {
    this.preference.set(preference);
    try {
      this.document.defaultView?.localStorage.setItem(preferenceKey, preference);
    } catch {
      // Storage can be unavailable in private browsing; the current preference still applies.
    }
    this.apply(this.resolvedTheme());
  }

  private readonly onSystemThemeChange = (): void => {
    this.systemPrefersDark.set(this.media?.matches ?? false);
    if (this.preference() === 'system') this.apply(this.resolvedTheme());
  };

  private readPreference(): ThemePreference {
    try {
      const value = this.document.defaultView?.localStorage.getItem(preferenceKey);
      return value === 'light' || value === 'dark' || value === 'system' ? value : 'system';
    } catch {
      return 'system';
    }
  }

  private apply(theme: 'light' | 'dark'): void {
    this.document.documentElement.dataset['theme'] = theme;
    this.document.documentElement.style.colorScheme = theme;
  }
}
