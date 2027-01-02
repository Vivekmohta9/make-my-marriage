import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-public-layout',
  standalone: true,
  imports: [RouterOutlet],
  template: `<main class="invitation-layout"><router-outlet /></main>`,
  styles: `:host{display:block;min-height:100dvh}.invitation-layout{min-height:100dvh;background:var(--mmm-background);color:var(--mmm-on-background)}`,
})
export class PublicLayoutComponent {}
