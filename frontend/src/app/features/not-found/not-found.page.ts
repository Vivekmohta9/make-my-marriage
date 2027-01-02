import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';

@Component({
  selector: 'app-not-found-page',
  standalone: true,
  imports: [RouterLink, MatButtonModule],
  template: `<main class="not-found"><p class="eyebrow">404</p><h1>We couldn't find that page</h1><a mat-flat-button color="primary" routerLink="/login">Return to sign in</a></main>`,
  styles: `.not-found{max-width:42rem;margin:12vh auto;padding:2rem;text-align:center}.eyebrow{color:var(--mmm-primary);font-weight:700}h1{font-size:clamp(1.8rem,5vw,3rem)}`,
})
export class NotFoundPage {}
