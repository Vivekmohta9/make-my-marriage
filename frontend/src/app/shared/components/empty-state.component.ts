import { Component, input } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  template: `<section class="empty-state" [attr.aria-label]="title()"><div class="empty-mark" aria-hidden="true">—</div><h2>{{ title() }}</h2><p>{{ message() }}</p><ng-content /></section>`,
  styles: `
    .empty-state{display:grid;justify-items:center;text-align:center;padding:2.5rem 1.25rem;border:1px dashed var(--mmm-outline);border-radius:1rem;color:var(--mmm-on-surface-variant)}
    .empty-mark{display:grid;place-items:center;width:2.5rem;height:2.5rem;border-radius:50%;background:var(--mmm-primary-container);color:var(--mmm-primary);font-size:1.3rem}
    h2{margin:1rem 0 .35rem;color:var(--mmm-on-surface);font-size:1rem}p{margin:0;max-width:34rem;line-height:1.6}
  `,
})
export class EmptyStateComponent {
  readonly title = input.required<string>();
  readonly message = input.required<string>();
}
