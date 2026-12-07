import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CreatedResponse } from '../../../shared/models/api.models';
import { PagedQuery, PagedResult } from '../../../shared/models/paged.models';
import { getAllPages, getPage } from '../../../shared/utils/paged-http';
import {
  CreateRoleRequest,
  RoleDetail,
  RoleListItem,
  UpdateRoleRequest,
} from '../models/authorization.models';

@Injectable({ providedIn: 'root' })
export class RolesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/authorization/roles`;

  getPage(query: PagedQuery): Observable<PagedResult<RoleListItem>> {
    return getPage<RoleListItem>(this.http, this.baseUrl, query);
  }

  /** Every active role (for drop-downs). */
  getAllActive(): Observable<RoleListItem[]> {
    return getAllPages<RoleListItem>(this.http, this.baseUrl, true);
  }

  getById(id: string): Observable<RoleDetail> {
    return this.http.get<RoleDetail>(`${this.baseUrl}/${id}`);
  }

  create(body: CreateRoleRequest): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, body);
  }

  update(id: string, body: UpdateRoleRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, body);
  }
}
