import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { SkeletonCellComponent } from '../../../shared/components/skeleton-cell.component';
import { pagedList } from '../../../shared/utils/paged-list';
import { PermissionsApi } from '../data-access/permissions-api.service';

@Component({
  selector: 'app-permission-list',
  imports: [
    ReactiveFormsModule,
    TableModule,
    SkeletonCellComponent,
    InputText,
    IconField,
    InputIcon,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './permission-list.component.html',
})
export class PermissionListComponent {
  private readonly permissionsApi = inject(PermissionsApi);

  protected readonly list = pagedList((q) => this.permissionsApi.getPage(q), { pageSize: 20 });
  protected readonly search = new FormControl('', { nonNullable: true });

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => this.list.setFilters({ search }));
  }
}
