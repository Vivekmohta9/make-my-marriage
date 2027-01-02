import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeadingComponent } from '../../shared/components/page-heading.component';

@Component({
  selector: 'app-feature-placeholder-page',
  standalone: true,
  imports: [PageHeadingComponent, EmptyStateComponent],
  template: `<app-page-heading [title]="title" description="This feature is part of the approved MVP and will be implemented in a later batch."/><app-empty-state [title]="title + ' workspace is not connected yet'" message="No records or sample business data are shown in this foundation." />`,
})
export class FeaturePlaceholderPage {
  private readonly route = inject(ActivatedRoute);
  readonly title = String(this.route.snapshot.data['pageTitle'] ?? 'Feature');
}
