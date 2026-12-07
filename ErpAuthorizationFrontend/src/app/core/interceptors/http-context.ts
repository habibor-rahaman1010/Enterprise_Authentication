import { HttpContextToken } from '@angular/common/http';

/** Do not attach the bearer token / do not try to refresh on 401 (login, refresh, logout calls). */
export const SKIP_AUTH = new HttpContextToken<boolean>(() => false);
/** The caller handles the error itself (e.g. inline form message) — no global toast. */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);
/** Internal: request was already retried after a token refresh. */
export const IS_RETRY = new HttpContextToken<boolean>(() => false);
