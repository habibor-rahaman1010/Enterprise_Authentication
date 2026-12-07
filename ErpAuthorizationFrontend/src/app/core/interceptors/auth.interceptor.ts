import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthStore } from '../auth/auth.store';
import { IS_RETRY, SKIP_AUTH } from './http-context';

/** 1) adds the bearer token to API calls  2) on 401 refreshes the token once (single-flight) and replays the request. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthStore);
  if (!req.url.startsWith(environment.apiUrl) || req.context.get(SKIP_AUTH)) return next(req);

  const withToken = (r: HttpRequest<unknown>, token: string | null) =>
    token ? r.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : r;

  return next(withToken(req, auth.accessToken())).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !req.context.get(IS_RETRY)
      ) {
        return auth.refresh().pipe(
          catchError((refreshError: unknown) => {
            if (refreshError instanceof HttpErrorResponse && refreshError.status === 401)
              auth.endSession('expired');
            return throwError(() => refreshError);
          }),
          switchMap((token) =>
            next(withToken(req.clone({ context: req.context.set(IS_RETRY, true) }), token)),
          ),
        );
      }
      return throwError(() => error);
    }),
  );
};
