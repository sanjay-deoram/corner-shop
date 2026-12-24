import { HttpErrorResponse } from '@angular/common/http';

/** The stable error code the API puts in every expected failure, or undefined for anything else. */
export function problemCode(error: unknown): string | undefined {
  return error instanceof HttpErrorResponse && typeof error.error?.code === 'string'
    ? error.error.code
    : undefined;
}
