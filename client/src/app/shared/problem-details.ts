import { HttpErrorResponse } from '@angular/common/http';

interface ProblemBody {
  title?: string;
  errors?: Record<string, string[]>;
}

/** Field errors from a 400/409 ValidationProblemDetails, first message per field. */
export function fieldErrors(error: unknown): Record<string, string> {
  const errors = problemOf(error)?.errors ?? {};
  return Object.fromEntries(
    Object.entries(errors)
      .filter(([, messages]) => messages.length > 0)
      .map(([field, messages]) => [field, messages[0]]),
  );
}

/** A sentence for failures the form can't attribute to a single field. */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return 'Could not reach the server. Check your connection and try again.';
  }
  return problemOf(error)?.title ?? 'Something went wrong. Try again.';
}

function problemOf(error: unknown): ProblemBody | null {
  return error instanceof HttpErrorResponse && typeof error.error === 'object' && error.error !== null
    ? (error.error as ProblemBody)
    : null;
}

/**
 * What to show above a form's buttons: messages for field errors the form
 * has no field for (e.g. "$.dueDate" from a JSON binding failure), or the
 * general description when the response carries no field errors at all.
 */
export function otherErrors(error: unknown, shownFields: readonly string[]): string {
  const fields = fieldErrors(error);
  if (Object.keys(fields).length === 0) {
    return describeError(error);
  }
  return Object.entries(fields)
    .filter(([field]) => !shownFields.includes(field))
    .map(([, message]) => message)
    .join(' ');
}
