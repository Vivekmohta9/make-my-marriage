import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeadingComponent } from '../../shared/components/page-heading.component';

@Component({
  selector: 'app-onboarding-placeholder-page',
  standalone: true,
  imports: [PageHeadingComponent, EmptyStateComponent],
  template: `<main class="onboarding-page"><app-page-heading title="Set up your wedding" description="The private workspace begins with one wedding."/><app-empty-state title="Wedding setup is not connected yet" message="The approved setup fields will be added with the authenticated API workflows." /></main>`,
  styles: `.onboarding-page{max-width:52rem;margin:8vh auto;padding:1.5rem}`,
})
export class OnboardingPlaceholderPage {}
