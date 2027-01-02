import { Component, input } from '@angular/core';

export type AppIconName =
  | 'dashboard' | 'events' | 'tasks' | 'guests' | 'expenses' | 'vendors'
  | 'organizers' | 'invitations' | 'settings' | 'menu' | 'sun' | 'moon'
  | 'system' | 'profile' | 'check' | 'arrow';

@Component({
  selector: 'app-icon',
  standalone: true,
  template: `
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
      @switch (name()) {
        @case ('dashboard') { <rect x="3" y="3" width="8" height="8" rx="1.5"/><rect x="14" y="3" width="7" height="5" rx="1.5"/><rect x="14" y="11" width="7" height="10" rx="1.5"/><rect x="3" y="14" width="8" height="7" rx="1.5"/> }
        @case ('events') { <rect x="3" y="5" width="18" height="16" rx="2"/><path d="M7 3v4M17 3v4M3 10h18M8 14h3M8 17h6"/> }
        @case ('tasks') { <circle cx="12" cy="12" r="9"/><path d="m8 12 2.5 2.5L16.5 9"/> }
        @case ('guests') { <circle cx="9" cy="8" r="3"/><path d="M3.5 20a5.5 5.5 0 0 1 11 0M16 5.5a3 3 0 0 1 0 5.8M17 14a5 5 0 0 1 3.5 4.8"/> }
        @case ('expenses') { <rect x="3" y="5" width="18" height="15" rx="2"/><path d="M3 9h18M7 15h3M16 14v3M14.5 15.5h3"/> }
        @case ('vendors') { <path d="M3 10 5 4h14l2 6M4 10v10h16V10M3 10a3 3 0 0 0 6 0 3 3 0 0 0 6 0 3 3 0 0 0 6 0M9 20v-5h6v5"/> }
        @case ('organizers') { <rect x="5" y="3" width="14" height="18" rx="2"/><circle cx="12" cy="9" r="2.5"/><path d="M8.5 16a3.5 3.5 0 0 1 7 0M9 5h6"/> }
        @case ('invitations') { <rect x="3" y="5" width="18" height="14" rx="2"/><path d="m4 7 8 6 8-6M8 10l-4 5M16 10l4 5"/> }
        @case ('settings') { <circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.7 1.7 0 0 0 .3 1.9l.1.1-1.7 2.9-.2-.1a1.7 1.7 0 0 0-1.8-.1 1.7 1.7 0 0 0-1 1.4v.2h-3.4v-.2a1.7 1.7 0 0 0-1-1.4 1.7 1.7 0 0 0-1.8.1l-.2.1L7 17l.1-.1a1.7 1.7 0 0 0 .3-1.9 1.7 1.7 0 0 0-1.4-1H5.8v-3.4H6a1.7 1.7 0 0 0 1.4-1 1.7 1.7 0 0 0-.3-1.9L7 7.6l1.7-2.9.2.1a1.7 1.7 0 0 0 1.8.1 1.7 1.7 0 0 0 1-1.4v-.2h3.4v.2a1.7 1.7 0 0 0 1 1.4 1.7 1.7 0 0 0 1.8-.1l.2-.1 1.7 2.9-.1.1a1.7 1.7 0 0 0-.3 1.9 1.7 1.7 0 0 0 1.4 1h.2V14h-.2a1.7 1.7 0 0 0-1.4 1Z"/> }
        @case ('menu') { <path d="M4 6h16M4 12h16M4 18h16"/> }
        @case ('sun') { <circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4M2 12h2m16 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/> }
        @case ('moon') { <path d="M20.5 15.2A8.5 8.5 0 0 1 8.8 3.5 8.5 8.5 0 1 0 20.5 15.2Z"/> }
        @case ('system') { <rect x="3" y="4" width="18" height="13" rx="2"/><path d="M8 21h8M12 17v4"/> }
        @case ('profile') { <circle cx="12" cy="8" r="3.5"/><path d="M4.5 21a7.5 7.5 0 0 1 15 0"/> }
        @case ('check') { <path d="m5 12 4 4L19 6"/> }
        @case ('arrow') { <path d="m9 18 6-6-6-6"/> }
      }
    </svg>
  `,
  styles: `:host{display:inline-flex;width:1.25rem;height:1.25rem;flex:none}:host svg{width:100%;height:100%}`,
})
export class AppIconComponent {
  readonly name = input.required<AppIconName>();
}
