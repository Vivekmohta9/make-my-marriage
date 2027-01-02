import { Routes } from '@angular/router';
import { AuthPlaceholderPage } from './features/auth/auth-placeholder.page';
import { OnboardingPlaceholderPage } from './features/onboarding/onboarding-placeholder.page';
import { PublicInvitationPlaceholderPage } from './features/public-invitation/public-invitation-placeholder.page';
import { AuthLayoutComponent } from './layouts/auth-layout/auth-layout.component';
import { OnboardingLayoutComponent } from './layouts/onboarding-layout/onboarding-layout.component';
import { PlanningLayoutComponent } from './layouts/planning-layout/planning-layout.component';
import { PublicLayoutComponent } from './layouts/public-layout/public-layout.component';

export function createRoutes(enablePreview: boolean): Routes {
  const routes: Routes = [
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
  ];

  if (enablePreview) {
    routes.push({
      path: '',
      component: PlanningLayoutComponent,
      children: [
        {
          path: 'dashboard',
          loadComponent: () => import('./features/dashboard/dashboard-page.component').then((m) => m.DashboardPageComponent),
          title: 'Dashboard | Make My Marriage',
        },
        ...[
          ['events', 'Events'],
          ['tasks', 'Tasks'],
          ['guests', 'Guests'],
          ['expenses', 'Expenses'],
          ['vendors', 'Vendors'],
          ['organizers', 'Organizers'],
          ['invitations', 'Invitations'],
        ].map(([path, title]) => ({
          path,
          loadComponent: () => import('./features/placeholder/feature-placeholder.page').then((m) => m.FeaturePlaceholderPage),
          data: { pageTitle: title },
          title: `${title} | Make My Marriage`,
        })),
        {
          path: 'settings/appearance',
          loadComponent: () => import('./features/settings/appearance-page.component').then((m) => m.AppearancePageComponent),
          title: 'Appearance settings | Make My Marriage',
        },
        { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      ],
    });
  }

  routes.push({ path: '', pathMatch: 'full', redirectTo: enablePreview ? 'dashboard' : 'login' });
  routes.push({ path: '**', loadComponent: () => import('./features/not-found/not-found.page').then((m) => m.NotFoundPage) });
  return routes;
}

export const routes = createRoutes(true);
