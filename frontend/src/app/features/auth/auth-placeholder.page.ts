import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeadingComponent } from '../../shared/components/page-heading.component';

@Component({
  selector: 'app-auth-placeholder-page',
  standalone: true,
  imports: [PageHeadingComponent, EmptyStateComponent],
  template: `<main class="auth-page"><a class="brand" href="/login"><span class="brand-mark">m</span>Make My Marriage</a><app-page-heading title="Welcome back" description="Private owner sign-in will be connected in Batch 3."/><app-empty-state title="Authentication is not implemented yet" message="No sign-in, account creation, or session action is available in this foundation." /></main>`,
  styles: `.auth-page{max-width:38rem;margin:8vh auto;padding:2rem 1.25rem}.brand{display:inline-flex;align-items:center;gap:.65rem;color:inherit;text-decoration:none;font-weight:650;margin-bottom:3rem}.brand-mark{display:grid;place-items:center;width:2.25rem;height:2.25rem;border-radius:.6rem;background:var(--mmm-primary);color:var(--mmm-on-primary);font-size:1.3rem}`,
})
export class AuthPlaceholderPage {}
