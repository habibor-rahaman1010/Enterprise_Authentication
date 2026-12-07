import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { NotificationService } from '../services/notification.service';
import { SKIP_ERROR_TOAST } from './http-context';

/** Global, consistent error toasts. Outermost interceptor, so it only sees FINAL errors (after token refresh was attempted). */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notify = inject(NotificationService);
  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && !req.context.get(SKIP_ERROR_TOAST)) {
        switch (error.status) {
          case 0:
            notify.error('Network error', 'Cannot reach the server. Check your connection.');
            break;
          case 401:
            break; // handled by AuthStore.endSession()
          case 403:
            notify.error('Access denied', 'You do not have permission to perform this action.');
            break;
          case 404:
            notify.warn(
              'Not found',
              extractMessage(error) ?? 'The requested item no longer exists.',
            );
            break;
          default:
            if (error.status >= 500)
              notify.error('Server error', 'Something went wrong. Please try again.');
            else
              notify.error('Request failed', extractMessage(error) ?? 'Please check your input.');
        }
      }
      return throwError(() => error);
    }),
  );
};

export function extractMessage(error: HttpErrorResponse): string | null {
  const body = error.error;
  if (typeof body === 'string' && body.trim()) return body;
  if (body?.message) return String(body.message);
  if (body?.errors && typeof body.errors === 'object')
    return Object.values(body.errors as Record<string, string[]>)
      .flat()
      .join(' ');
  if (body?.title) return String(body.title);
  return null;
}
