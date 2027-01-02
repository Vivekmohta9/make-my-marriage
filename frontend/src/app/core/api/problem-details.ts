export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  code?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export class ApiProblemError extends Error {
  constructor(
    readonly status: number,
    readonly problem: ProblemDetails,
    readonly requestId?: string,
  ) {
    super(problem.detail ?? problem.title ?? 'The request could not be completed.');
    this.name = 'ApiProblemError';
  }
}
