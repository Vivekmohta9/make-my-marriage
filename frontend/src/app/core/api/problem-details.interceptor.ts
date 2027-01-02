import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ApiProblemError, ProblemDetails } from './problem-details';

export const problemDetailsInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) return throwError(() => error);

      if (!isProblemDetails(error.error)) return throwError(() => error);
      const body = error.error;
      if (typeof body.status !== 'number' && typeof body.type !== 'string' && typeof body.code !== 'string') {
        return throwError(() => error);
      }
      const requestId = error.headers.get('X-Request-Id') ?? undefined;
      return throwError(() => new ApiProblemError(error.status, body, requestId));
    }),
  );

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
