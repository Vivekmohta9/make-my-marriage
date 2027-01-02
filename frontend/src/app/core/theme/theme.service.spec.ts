import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  let media: { matches: boolean; addEventListener: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    media = { matches: false, addEventListener: vi.fn() };
    Object.defineProperty(window, 'matchMedia', { configurable: true, value: vi.fn(() => media) });
    TestBed.configureTestingModule({});
  });

  afterEach(() => {
    document.documentElement.removeAttribute('data-theme');
    document.documentElement.style.colorScheme = '';
    localStorage.clear();
  });

  it('uses the system preference by default and applies the system theme', () => {
    const service = TestBed.inject(ThemeService);
    service.initialize();

    expect(service.preference()).toBe('system');
    expect(document.documentElement.dataset['theme']).toBe('light');
  });

  it('restores a valid saved preference and applies it before the shell renders', () => {
    localStorage.setItem('mmm.theme', 'dark');
    const service = TestBed.inject(ThemeService);
    service.initialize();

    expect(service.preference()).toBe('dark');
    expect(document.documentElement.dataset['theme']).toBe('dark');
    expect(document.documentElement.style.colorScheme).toBe('dark');
  });

  it('persists user selection and updates the document theme', () => {
    const service = TestBed.inject(ThemeService);
    service.initialize();
    service.setPreference('light');

    expect(localStorage.getItem('mmm.theme')).toBe('light');
    expect(document.documentElement.dataset['theme']).toBe('light');
  });

  it('updates the resolved theme when the system preference changes', () => {
    const service = TestBed.inject(ThemeService);
    service.initialize();
    const listener = media.addEventListener.mock.calls[0]?.[1] as (() => void) | undefined;
    media.matches = true;
    listener?.();

    expect(document.documentElement.dataset['theme']).toBe('dark');
  });
});
