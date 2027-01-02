import { Injectable, signal } from '@angular/core';

const sidebarPreferenceKey = 'mmm.sidebar-expanded';

@Injectable({ providedIn: 'root' })
export class UiPreferencesService {
  readonly sidebarExpanded = signal(this.readSidebarPreference());

  setSidebarExpanded(expanded: boolean): void {
    this.sidebarExpanded.set(expanded);
    try {
      localStorage.setItem(sidebarPreferenceKey, String(expanded));
    } catch {
      // The preference remains active for this session if storage is unavailable.
    }
  }

  private readSidebarPreference(): boolean {
    try {
      return localStorage.getItem(sidebarPreferenceKey) !== 'false';
    } catch {
      return true;
    }
  }
}
