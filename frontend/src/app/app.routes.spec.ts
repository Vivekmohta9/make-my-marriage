import { createRoutes } from './app.routes';
import { routes as productionRoutes } from './app.routes.production';

describe('application routes', () => {
  it('keeps private shell routes out of production configuration', () => {
    const paths = productionRoutes.map((route) => route.path);

    expect(paths).toContain('login');
    expect(paths).toContain('setup');
    expect(paths).toContain('invite/:token');
    expect(paths).not.toContain('dashboard');
    expect(productionRoutes.some((route) => route.path === '' && route.children !== undefined)).toBe(false);
  });

  it('adds the planning shell only for an enabled development preview', () => {
    const previewRoutes = createRoutes(true);
    const shellRoute = previewRoutes.find((route) => route.path === '' && route.children !== undefined);
    const paths = shellRoute?.children?.map((route) => route.path);

    expect(paths).toContain('dashboard');
    expect(paths).toContain('events');
    expect(paths).toContain('organizers');
    expect(paths).toContain('tasks');
    expect(paths).toContain('guests');
    expect(paths).toContain('vendors');
    expect(paths).toContain('expenses');
    expect(paths).toContain('invitations');
    expect(paths).toContain('settings/appearance');
  });
});
