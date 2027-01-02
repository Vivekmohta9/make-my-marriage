import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-onboarding-layout',
  standalone: true,
  imports: [RouterOutlet],
  template: `<main class="onboarding-layout"><router-outlet /></main>`,
  styles: `:host{display:block;min-height:100dvh}.onboarding-layout{min-height:100dvh;background:var(--mmm-background);color:var(--mmm-on-background)}`,
})
export class OnboardingLayoutComponent {}
