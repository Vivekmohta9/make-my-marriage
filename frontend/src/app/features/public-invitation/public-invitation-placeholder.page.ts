import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-public-invitation-placeholder-page',
  standalone: true,
  imports: [EmptyStateComponent],
  template: `
    <section class="public-invitation">
      <p class="eyebrow">Make My Marriage</p>
      <h1>A day to remember</h1>
      <p class="lead">A celebration shared with the people who matter most.</p>
      <app-empty-state title="Invitation details are not available yet" message="This public page is a visual foundation. Invitation data will come from the approved public API in a later batch." />
    </section>
  `,
  styles: `
    .public-invitation{max-width:52rem;margin:4rem auto;padding:2rem 1.25rem;text-align:center}
    .eyebrow{color:var(--mmm-primary);text-transform:uppercase;letter-spacing:.12em;font-size:.75rem;font-weight:650}
    h1{margin:1rem 0;font-family:'Playfair Display',Georgia,serif;font-size:clamp(2.4rem,8vw,4rem);font-weight:500;letter-spacing:-.03em}
    .lead{margin:0 auto 2.5rem;color:var(--mmm-on-surface-variant);font-size:1.1rem;line-height:1.6;max-width:36rem}
  `,
})
export class PublicInvitationPlaceholderPage {}
