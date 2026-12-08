import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { Button } from 'primeng/button';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { AuthStore } from '../../../core/auth/auth.store';
import { Permissions } from '../../../core/auth/permissions';
import { AuthorizationRealtimeService } from '../../../core/realtime/authorization-realtime.service';
import { SkeletonCellComponent } from '../../../shared/components/skeleton-cell.component';
import { pagedList } from '../../../shared/utils/paged-list';
import { RolesApi } from '../data-access/roles-api.service';
import { STATUS_FILTER_OPTIONS } from '../models/status-filter';

@Component({
  selector: 'app-role-list',
  imports: [
    ReactiveFormsModule,
    TableModule,
    SkeletonCellComponent,
    Button,
    Tag,
    InputText,
    IconField,
    InputIcon,
    Select,
  ],
  templateUrl: './role-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoleListComponent {
  private readonly rolesApi = inject(RolesApi);

  private readonly router = inject(Router);
  private readonly realtime = inject(AuthorizationRealtimeService);
  protected readonly auth = inject(AuthStore);

  protected readonly Permissions = Permissions;
  protected readonly statusOptions = STATUS_FILTER_OPTIONS;
  protected readonly list = pagedList((q) => this.rolesApi.getPage(q));
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<boolean | null>(null);

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => this.list.setFilters({ search }));
    this.status.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((isActive) => this.list.setFilters({ isActive }));
    // Realtime: another admin changed a role -> reload this page of data.
    this.realtime
      .entityChanges$('roles')
      .pipe(debounceTime(250), takeUntilDestroyed())
      .subscribe(() => this.list.load());
  }

  protected create(): void {
    void this.router.navigate(['/authorization/roles/new']);
  }
  protected edit(id: string): void {
    void this.router.navigate(['/authorization/roles', id]);
  }
}
