import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, of, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';

export type HealthStatus = 'healthy' | 'unavailable';
export type HealthEndpoint = 'live' | 'ready';

@Injectable({ providedIn: 'root' })
export class HealthApiService {
  private readonly http = inject(HttpClient);

  check(endpoint: HealthEndpoint): Observable<{ status: HealthStatus }> {
    return this.http.get<{ status: HealthStatus }>(`${environment.apiBasePath}/health/${endpoint}`).pipe(
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 503 && error.error?.status === 'unavailable') {
          return of({ status: 'unavailable' as const });
        }
        return throwError(() => error);
      }),
    );
  }
}
