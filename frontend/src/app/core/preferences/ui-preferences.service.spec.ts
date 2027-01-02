import { TestBed } from '@angular/core/testing';
import { UiPreferencesService } from './ui-preferences.service';

describe('UiPreferencesService', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
  });

  afterEach(() => localStorage.clear());

  it('defaults the sidebar to expanded', () => {
    expect(TestBed.inject(UiPreferencesService).sidebarExpanded()).toBe(true);
  });

  it('persists expanded and collapsed preferences', () => {
    const service = TestBed.inject(UiPreferencesService);
    service.setSidebarExpanded(false);
    expect(service.sidebarExpanded()).toBe(false);
    expect(localStorage.getItem('mmm.sidebar-expanded')).toBe('false');

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({});
    expect(TestBed.inject(UiPreferencesService).sidebarExpanded()).toBe(false);
  });
});
