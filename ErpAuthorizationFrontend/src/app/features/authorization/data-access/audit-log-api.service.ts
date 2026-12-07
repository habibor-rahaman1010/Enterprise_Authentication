import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AuditLogQuery, PagedResult } from '../../../shared/models/paged.models';
import { toPageParams } from '../../../shared/utils/paged-http';
import { AuditLogItem } from '../models/authorization.models';

@Injectable({ providedIn: 'root' })
export class AuditLogApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/authorization/audit-logs`;

  getPage(query: AuditLogQuery): Observable<PagedResult<AuditLogItem>> {
    let params = toPageParams({ ...query, isActive: null });

    if (query.action) {
      params = params.set('action', query.action);
    }
    if (query.from) {
      params = params.set('from', query.from);
    }
    if (query.to) {
      params = params.set('to', query.to);
    }

    return this.http.get<PagedResult<AuditLogItem>>(this.baseUrl, { params });
  }

  /** Distinct action names for the filter drop-down. */
  getActions(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/actions`);
  }
}
