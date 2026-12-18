import { HttpErrorResponse } from '@angular/common/http';

/** Turns a failed request into something a person can act on. The API explains broken rules in `detail`. */
export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0 || error.status === 502 || error.status === 504)
      return "We can't reach the claims service. Check your connection and try again.";
    if (error.status === 404) return "We can't find that claim.";

    const problem = error.error as { detail?: string; errors?: Record<string, string[]> } | null;
    const invalid = Object.values(problem?.errors ?? {}).flat();
    if (invalid.length) return invalid.join(' ');
    if (problem?.detail) return problem.detail;
  }
  return 'Something went wrong on our side. Try again in a moment.';
}
