import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedQuery, PagedResult } from '../../../shared/models/paged.models';
import { getAllPages, getPage } from '../../../shared/utils/paged-http';
import { PermissionListItem } from '../models/authorization.models';

/** The read-only permission catalog. */
@Injectable({ providedIn: 'root' })
export class PermissionsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/authorization/permissions`;

  getPage(query: PagedQuery): Observable<PagedResult<PermissionListItem>> {
    return getPage<PermissionListItem>(this.http, this.baseUrl, query);
  }

  getAll(): Observable<PermissionListItem[]> {
    return getAllPages<PermissionListItem>(this.http, this.baseUrl);
  }
}
