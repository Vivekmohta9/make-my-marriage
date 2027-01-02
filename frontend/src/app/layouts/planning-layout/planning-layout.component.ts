import { BreakpointObserver } from '@angular/cdk/layout';
import { toSignal } from '@angular/core/rxjs-interop';
import { Component, computed, inject, signal } from '@angular/core';
import { TitleCasePipe } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatTooltipModule } from '@angular/material/tooltip';
import { map, startWith } from 'rxjs';
import { ThemeService } from '../../core/theme/theme.service';
import { UiPreferencesService } from '../../core/preferences/ui-preferences.service';
import { AppIconComponent, AppIconName } from '../../shared/components/app-icon.component';

interface NavigationItem { label: string; path: string; icon: AppIconName }

@Component({
  selector: 'app-planning-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TitleCasePipe, MatButtonModule, MatMenuModule, MatSidenavModule, MatTooltipModule, AppIconComponent],
  templateUrl: './planning-layout.component.html',
  styleUrl: './planning-layout.component.scss',
})
export class PlanningLayoutComponent {
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly uiPreferences = inject(UiPreferencesService);
  private readonly themeService = inject(ThemeService);
  private readonly mobileState = toSignal(
    this.breakpointObserver.observe('(max-width: 900px)').pipe(map((state) => state.matches), startWith(false)),
    { initialValue: false },
  );

  readonly isMobile = computed(() => this.mobileState());
  readonly sidebarExpanded = this.uiPreferences.sidebarExpanded;
  readonly mobileDrawerOpen = signal(false);
  readonly primaryItems: NavigationItem[] = [
    { label: 'Dashboard', path: '/dashboard', icon: 'dashboard' },
    { label: 'Events', path: '/events', icon: 'events' },
    { label: 'Tasks', path: '/tasks', icon: 'tasks' },
    { label: 'Guests', path: '/guests', icon: 'guests' },
    { label: 'Expenses', path: '/expenses', icon: 'expenses' },
  ];
  readonly managementItems: NavigationItem[] = [
    { label: 'Vendors', path: '/vendors', icon: 'vendors' },
    { label: 'Organizers', path: '/organizers', icon: 'organizers' },
    { label: 'Invitations', path: '/invitations', icon: 'invitations' },
  ];
  readonly themePreference = this.themeService.preference;

  toggleSidebar(): void { this.uiPreferences.setSidebarExpanded(!this.sidebarExpanded()); }
  openMobileDrawer(): void { this.mobileDrawerOpen.set(true); }
  closeMobileDrawer(): void { this.mobileDrawerOpen.set(false); }
  setTheme(preference: 'light' | 'dark' | 'system'): void { this.themeService.setPreference(preference); }
}
