import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from '../../core/api/problem-details';
import { HealthApiService } from '../../core/api/health-api.service';
import { PageHeadingComponent } from '../../shared/components/page-heading.component';

@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [PageHeadingComponent, MatButtonModule],
  template: `
    <app-page-heading title="Your wedding journey" description="A calm overview of the planning ahead."></app-page-heading>
    <section class="countdown-card" aria-label="Wedding countdown preview">
      <div><p>Planning workspace preview</p><h2>Make room for what matters</h2><span>Wedding details will appear after setup is connected.</span></div>
      <span class="rings" aria-hidden="true">∞</span>
    </section>
    <section class="metric-grid" aria-label="Dashboard summary placeholders">
      <article class="metric-card"><span>Wedding budget</span><strong>Not set</strong><small>Budget data is not connected</small></article>
      <article class="metric-card"><span>Guest confirmations</span><strong>—</strong><small>Attendance data is not connected</small></article>
      <article class="metric-card"><span>Task progress</span><strong>—</strong><small>Task data is not connected</small></article>
      <article class="metric-card"><span>Wedding events</span><strong>—</strong><small>Event data is not connected</small></article>
    </section>
    <section class="dashboard-grid">
      <article class="panel budget-panel"><header><div><h2>Budget overview</h2><p>Finance summaries will be calculated by the approved backend.</p></div></header><div class="budget-placeholder"><div class="ring-placeholder" aria-hidden="true"></div><span>No financial records are connected</span></div></article>
      <article class="panel"><header><div><h2>Upcoming events</h2><p>Your next wedding moments</p></div></header><div class="placeholder-list"><div class="placeholder-line"></div><div class="placeholder-line"></div><div class="placeholder-line"></div></div><p class="panel-note">No event data is shown in this preview.</p></article>
      <article class="panel"><header><div><h2>Priority tasks</h2><p>Keep the important details moving</p></div></header><div class="placeholder-list"><div class="placeholder-line"></div><div class="placeholder-line"></div><div class="placeholder-line"></div></div><p class="panel-note">Task state and due dates will come from the API.</p></article>
      <article class="panel"><header><div><h2>Guest RSVP overview</h2><p>Manual attendance by selected event</p></div></header><div class="rsvp-empty">Attendance summaries are not connected.</div></article>
      <article class="panel"><header><div><h2>Outstanding payments</h2><p>Payment records remain private</p></div></header><div class="rsvp-empty">Expense data is not connected.</div></article>
      <article class="panel"><header><div><h2>Digital invitation</h2></div><span class="status-pill">Not connected</span></header><div class="invitation-placeholder"><span aria-hidden="true">♡</span><span>Invitation status is not available yet.</span></div></article>
    </section>
    <section class="panel health-panel" aria-labelledby="backend-status-title">
      <header><div><h2 id="backend-status-title">Backend connection</h2><p>Checks the existing .NET health endpoints through the local API proxy.</p></div><button mat-stroked-button type="button" [disabled]="checking()" (click)="checkHealth()">{{ checking() ? 'Checking…' : 'Check backend' }}</button></header>
      <p class="health-result" aria-live="polite">{{ healthMessage() }}</p>
      @if (requestId()) { <p class="request-id">Request ID: {{ requestId() }}</p> }
    </section>
  `,
  styleUrl: './dashboard-page.component.scss',
})
export class DashboardPageComponent {
  private readonly healthApi = inject(HealthApiService);
  readonly checking = signal(false);
  readonly healthMessage = signal('Not checked.');
  readonly requestId = signal<string | null>(null);

  async checkHealth(): Promise<void> {
    this.checking.set(true);
    this.requestId.set(null);
    try {
      const [live, ready] = await Promise.all([
        firstValueFrom(this.healthApi.check('live')),
        firstValueFrom(this.healthApi.check('ready')),
      ]);
      this.healthMessage.set(`Liveness: ${live.status}. Database readiness: ${ready.status}.`);
    } catch (error: unknown) {
      if (error instanceof ApiProblemError) {
        this.healthMessage.set(`Backend request failed with HTTP ${error.status}.`);
        this.requestId.set(error.requestId ?? error.problem.traceId ?? null);
      } else if (error instanceof HttpErrorResponse) {
        this.healthMessage.set('The backend could not be reached. Check that the API and development proxy are running.');
      } else {
        this.healthMessage.set('Backend status is unavailable.');
      }
    } finally {
      this.checking.set(false);
    }
  }
}
