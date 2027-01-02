import { Component, input } from '@angular/core';

@Component({
  selector: 'app-page-heading',
  standalone: true,
  template: `<div class="page-heading"><div><h1>{{ title() }}</h1><p>{{ description() }}</p></div><ng-content /></div>`,
  styles: `
    .page-heading{display:flex;align-items:flex-start;justify-content:space-between;gap:1rem;margin-bottom:1.5rem}
    h1{margin:0;font-size:clamp(1.75rem,2.6vw,2.25rem);line-height:1.2;font-weight:650;letter-spacing:-.035em}
    p{margin:.4rem 0 0;color:var(--mmm-on-surface-variant)}
    @media(max-width:600px){.page-heading{display:block}.page-heading ::ng-deep .heading-action{margin-top:1rem}}
  `,
})
export class PageHeadingComponent {
  readonly title = input.required<string>();
  readonly description = input.required<string>();
}
