/** Field errors from a 400/409 ValidationProblemDetails, first message per field. */
export function fieldErrors(error: unknown): Record<string, string> {
  throw new Error('not implemented');
}

/** A sentence to show when the request failed for a reason the form can't attribute to a field. */
export function describeError(error: unknown): string {
  throw new Error('not implemented');
}
