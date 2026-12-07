import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CreatedResponse, MessageResponse } from '../../../shared/models/api.models';
import { PagedQuery, PagedResult } from '../../../shared/models/paged.models';
import { getPage } from '../../../shared/utils/paged-http';
import { AssignUserRequest, CreateUserRequest, UserListItem } from '../models/authorization.models';

/** User lifecycle and access assignment. */
@Injectable({ providedIn: 'root' })
export class UsersApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/authorization/users`;

  getPage(query: PagedQuery): Observable<PagedResult<UserListItem>> {
    return getPage<UserListItem>(this.http, this.baseUrl, query);
  }

  create(body: CreateUserRequest): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, body);
  }

  setActive(userId: string, isActive: boolean): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${userId}`, { isActive });
  }

  resetPassword(userId: string, newPassword: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${userId}/password`, { newPassword });
  }

  delete(userId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${userId}`);
  }

  /** Gives the user exactly one role or one role group. */
  assignAccess(userId: string, body: AssignUserRequest): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(`${this.baseUrl}/${userId}/assignment`, body);
  }

  removeAccess(userId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${userId}/assignment`);
  }
}
