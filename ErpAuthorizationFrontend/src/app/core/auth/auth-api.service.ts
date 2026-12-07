import { HttpClient, HttpContext, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_AUTH, SKIP_ERROR_TOAST } from '../interceptors/http-context';
import {
  AccessTokenResponse,
  LoginRequest,
  LoginResult,
  Me,
  RegisterRequest,
  RegisterResult,
} from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/auth`;

  /**
   * - withCredentials: lets the browser send/receive the HttpOnly refresh-token cookie across origins.
   * - X-Requested-With: custom header = CSRF defence (forces a CORS pre-flight that only our origin passes; the API rejects calls without it).
   */
  private readonly options = () => ({
    withCredentials: true,
    headers: new HttpHeaders({ 'X-Requested-With': 'XMLHttpRequest' }),
    context: new HttpContext().set(SKIP_AUTH, true).set(SKIP_ERROR_TOAST, true),
  });

  register(body: RegisterRequest): Observable<RegisterResult> {
    return this.http.post<RegisterResult>(`${this.base}/register`, body, this.options());
  }
  login(body: LoginRequest): Observable<LoginResult> {
    return this.http.post<LoginResult>(`${this.base}/login`, body, this.options());
  }
  refresh(): Observable<AccessTokenResponse> {
    return this.http.post<AccessTokenResponse>(`${this.base}/refresh`, null, this.options());
  }
  logout(): Observable<void> {
    return this.http.post<void>(`${this.base}/logout`, null, this.options());
  }
  me(): Observable<Me> {
    return this.http.get<Me>(`${this.base}/me`);
  }
}
