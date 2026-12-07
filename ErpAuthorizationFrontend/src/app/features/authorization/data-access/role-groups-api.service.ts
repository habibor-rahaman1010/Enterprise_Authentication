import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CreatedResponse } from '../../../shared/models/api.models';
import { PagedQuery, PagedResult } from '../../../shared/models/paged.models';
import { getAllPages, getPage } from '../../../shared/utils/paged-http';
import {
  CreateRoleGroupRequest,
  RoleGroupDetail,
  RoleGroupListItem,
  UpdateRoleGroupRequest,
} from '../models/authorization.models';

@Injectable({ providedIn: 'root' })
export class RoleGroupsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/authorization/role-groups`;

  getPage(query: PagedQuery): Observable<PagedResult<RoleGroupListItem>> {
    return getPage<RoleGroupListItem>(this.http, this.baseUrl, query);
  }

  /** Every active role group (for drop-downs). */
  getAllActive(): Observable<RoleGroupListItem[]> {
    return getAllPages<RoleGroupListItem>(this.http, this.baseUrl, true);
  }

  getById(id: string): Observable<RoleGroupDetail> {
    return this.http.get<RoleGroupDetail>(`${this.baseUrl}/${id}`);
  }

  create(body: CreateRoleGroupRequest): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, body);
  }

  update(id: string, body: UpdateRoleGroupRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, body);
  }
}
