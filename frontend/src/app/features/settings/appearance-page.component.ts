import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatRadioModule } from '@angular/material/radio';
import { ThemePreference, ThemeService } from '../../core/theme/theme.service';
import { UiPreferencesService } from '../../core/preferences/ui-preferences.service';
import { PageHeadingComponent } from '../../shared/components/page-heading.component';
import { AppIconComponent } from '../../shared/components/app-icon.component';

@Component({
  selector: 'app-appearance-page',
  standalone: true,
  imports: [PageHeadingComponent, RouterLink, MatRadioModule, MatButtonModule, AppIconComponent],
  template: `
    <app-page-heading title="Settings" description="Manage the appearance of your planning workspace." />
    <nav class="settings-tabs" aria-label="Settings sections"><a class="selected" routerLink="/settings/appearance" aria-current="page">Appearance</a><span>Other settings will be available with their features.</span></nav>
    <section class="settings-panel" aria-labelledby="theme-title">
      <header><h2 id="theme-title">Theme</h2><p>Choose how Make My Marriage looks across your planning workspace.</p></header>
      <mat-radio-group class="theme-options" aria-label="Theme preference" [value]="theme.preference()" (change)="setTheme($event.value)">
        <mat-radio-button value="light"><span class="preview-swatch light-swatch" aria-hidden="true"></span><strong>Light</strong><app-icon name="sun" /></mat-radio-button>
        <mat-radio-button value="dark"><span class="preview-swatch dark-swatch" aria-hidden="true"></span><strong>Dark</strong><app-icon name="moon" /></mat-radio-button>
        <mat-radio-button value="system"><span class="preview-swatch system-swatch" aria-hidden="true"></span><strong>System</strong><app-icon name="system" /></mat-radio-button>
      </mat-radio-group>
      <div class="settings-divider"></div>
      <fieldset class="sidebar-options"><legend>Sidebar navigation</legend><p>Choose whether the left navigation starts expanded or collapsed on desktop.</p>
        <mat-radio-group aria-label="Sidebar width preference" [value]="sidebarExpanded() ? 'expanded' : 'collapsed'" (change)="setSidebar($event.value)">
          <mat-radio-button value="expanded"><strong>Expanded</strong><small>Show icons and section labels</small></mat-radio-button>
          <mat-radio-button value="collapsed"><strong>Collapsed</strong><small>Compact icon-only rail</small></mat-radio-button>
        </mat-radio-group>
      </fieldset>
      <div class="settings-footer"><span aria-live="polite">Preferences are saved on this device.</span><button mat-flat-button color="primary" type="button" (click)="save()">Save preferences</button></div>
    </section>
  `,
  styleUrl: './appearance-page.component.scss',
})
export class AppearancePageComponent {
  readonly theme = inject(ThemeService);
  private readonly uiPreferences = inject(UiPreferencesService);
  readonly sidebarExpanded = this.uiPreferences.sidebarExpanded;

  setTheme(value: string): void {
    if (value === 'light' || value === 'dark' || value === 'system') this.theme.setPreference(value as ThemePreference);
  }

  setSidebar(value: string): void {
    if (value === 'expanded' || value === 'collapsed') this.uiPreferences.setSidebarExpanded(value === 'expanded');
  }

  save(): void {
    this.theme.setPreference(this.theme.preference());
    this.uiPreferences.setSidebarExpanded(this.sidebarExpanded());
  }
}
