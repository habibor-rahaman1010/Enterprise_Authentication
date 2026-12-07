import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { MessageResponse } from '../../../shared/models/api.models';

/** Sample business endpoint, protected by "Sales.ProformaInvoice.Update". */
@Injectable({ providedIn: 'root' })
export class DemoApi {
  private readonly http = inject(HttpClient);

  updateProformaInvoice(): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(`${environment.apiUrl}/api/demo/update-pi`, {});
  }
}
