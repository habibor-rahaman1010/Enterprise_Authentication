import { Injectable } from '@angular/core';

/**
 * The refresh token is an HttpOnly cookie, so the browser app cannot tell whether a session exists.
 * This flag is NOT a secret (it holds no token) — it only avoids a pointless refresh call (and a console 401) for first-time visitors.
 */
@Injectable({ providedIn: 'root' })
export class SessionHint {
  private readonly key = 'erp.has-session';

  get exists(): boolean {
    try {
      return localStorage.getItem(this.key) === '1';
    } catch {
      return false;
    }
  }
  set(value: boolean): void {
    try {
      value ? localStorage.setItem(this.key, '1') : localStorage.removeItem(this.key);
    } catch {
      /* storage unavailable */
    }
  }
}
