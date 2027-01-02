import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiProblemError } from './problem-details';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('problemDetailsInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([problemDetailsInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('maps RFC Problem Details and the response correlation header into a typed error', () => {
    let received: unknown;
    http.get('/api/v1/example').subscribe({ error: (error: unknown) => (received = error) });
    controller.expectOne('/api/v1/example').flush(
      { type: 'about:blank', title: 'Request invalid', status: 422, code: 'BUSINESS_RULE_VIOLATION', traceId: 'body-id', errors: { name: ['Required'] } },
      { status: 422, statusText: 'Unprocessable Entity', headers: { 'X-Request-Id': 'header-id' } },
    );

    expect(received).toBeInstanceOf(ApiProblemError);
    const error = received as ApiProblemError;
    expect(error.status).toBe(422);
    expect(error.problem.code).toBe('BUSINESS_RULE_VIOLATION');
    expect(error.problem.errors?.['name']).toEqual(['Required']);
    expect(error.requestId).toBe('header-id');
  });

  it('does not retry a failed non-idempotent request', () => {
    let status = 0;
    http.post('/api/v1/weddings', { partnerOneName: 'Example' }).subscribe({ error: (error: ApiProblemError) => (status = error.status) });
    controller.expectOne('/api/v1/weddings').flush(
      { type: 'about:blank', title: 'Invalid', status: 400, code: 'VALIDATION_FAILED' },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(status).toBe(400);
    controller.expectNone('/api/v1/weddings');
  });
});
