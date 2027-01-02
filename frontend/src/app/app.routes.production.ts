import { Routes } from '@angular/router';
import { AuthPlaceholderPage } from './features/auth/auth-placeholder.page';
import { NotFoundPage } from './features/not-found/not-found.page';
import { OnboardingPlaceholderPage } from './features/onboarding/onboarding-placeholder.page';
import { PublicInvitationPlaceholderPage } from './features/public-invitation/public-invitation-placeholder.page';
import { AuthLayoutComponent } from './layouts/auth-layout/auth-layout.component';
import { OnboardingLayoutComponent } from './layouts/onboarding-layout/onboarding-layout.component';
import { PublicLayoutComponent } from './layouts/public-layout/public-layout.component';

export const routes: Routes = [
  {
    path: 'login',
    component: AuthLayoutComponent,
    children: [{ path: '', component: AuthPlaceholderPage }],
    title: 'Sign in | Make My Marriage',
  },
  {
    path: 'setup',
    component: OnboardingLayoutComponent,
    children: [{ path: '', component: OnboardingPlaceholderPage }],
    title: 'Wedding setup | Make My Marriage',
  },
  {
    path: 'invite/:token',
    component: PublicLayoutComponent,
    children: [{ path: '', component: PublicInvitationPlaceholderPage }],
    title: 'Wedding invitation | Make My Marriage',
  },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', component: NotFoundPage },
];
