import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-auth-layout',
  standalone: true,
  imports: [RouterOutlet],
  template: `<main class="auth-layout"><router-outlet /></main>`,
  styles: `:host{display:block;min-height:100dvh}.auth-layout{min-height:100dvh;background:var(--mmm-background);color:var(--mmm-on-background)}`,
})
export class AuthLayoutComponent {}
