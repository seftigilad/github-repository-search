import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models/api.models';

/**
 * Turns any error from an API call into a short message that can be shown to the user.
 *
 * Order of preference: a friendly text for well-known statuses, then the server's
 * ProblemDetails `detail`, then the first validation message, then its `title`.
 */
export function toUserMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }

  switch (error.status) {
    case 0:
      // No HTTP response at all: the backend is down or unreachable.
      return 'Cannot reach the server. Make sure the backend is running and try again.';
    case 401:
      return 'Your session has expired. Please log in again.';
    case 429:
      return "GitHub's search limit was reached. Please try again in a minute.";
  }

  const problem = asProblemDetails(error.error);
  const firstValidationMessage = problem?.errors
    ? Object.values(problem.errors).flat()[0]
    : undefined;

  return (
    problem?.detail ||
    firstValidationMessage ||
    problem?.title ||
    `The request failed (HTTP ${error.status}). Please try again.`
  );
}

/** Returns the body as ProblemDetails if it looks like one, otherwise undefined. */
function asProblemDetails(body: unknown): ProblemDetails | undefined {
  return body !== null && typeof body === 'object' ? (body as ProblemDetails) : undefined;
}
