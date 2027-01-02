import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { HealthApiService } from './health-api.service';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('HealthApiService', () => {
  let service: HealthApiService;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([problemDetailsInterceptor])), provideHttpClientTesting()],
    });
    service = TestBed.inject(HealthApiService);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('uses the relative versioned API path', async () => {
    const result = firstValueFrom(service.check('live'));
    controller.expectOne('/api/v1/health/live').flush({ status: 'healthy' });
    await expect(result).resolves.toEqual({ status: 'healthy' });
  });

  it('treats the documented readiness 503 body as unavailable status', async () => {
    const result = firstValueFrom(service.check('ready'));
    controller.expectOne('/api/v1/health/ready').flush(
      { status: 'unavailable' },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await expect(result).resolves.toEqual({ status: 'unavailable' });
  });
});
