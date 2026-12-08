import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { AuthorizationRealtimeService } from '../../../core/realtime/authorization-realtime.service';
import { AuditLogQuery } from '../../../shared/models/paged.models';
import { AuditLogItem } from '../models/authorization.models';
import { SkeletonCellComponent } from '../../../shared/components/skeleton-cell.component';
import { pagedList } from '../../../shared/utils/paged-list';
import { AuditLogApi } from '../data-access/audit-log-api.service';

type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary';

@Component({
  selector: 'app-audit-log-list',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    TableModule,
    SkeletonCellComponent,
    Button,
    Tag,
    InputText,
    IconField,
    InputIcon,
    Select,
    DatePicker,
  ],
  templateUrl: './audit-log-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditLogListComponent {
  private readonly auditLogApi = inject(AuditLogApi);

  private readonly realtime = inject(AuthorizationRealtimeService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly list = pagedList<AuditLogItem, AuditLogQuery>(
    (q) => this.auditLogApi.getPage(q),
    { pageSize: 20, action: null, from: null, to: null },
  );

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly action = new FormControl<string | null>(null);
  protected readonly range = new FormControl<(Date | null)[] | null>(null);
  protected readonly actionOptions = signal<{ label: string; value: string | null }[]>([
    { label: 'All actions', value: null },
  ]);

  constructor() {
    this.loadActions();

    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => this.list.setFilters({ search }));
    this.action.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((action) => this.list.setFilters({ action }));
    this.range.valueChanges.pipe(takeUntilDestroyed()).subscribe((value) => {
      const [start, end] = value ?? [null, null];
      if (start && !end) return; // wait until the range is complete
      this.list.setFilters({
        from: start ? this.startOfDay(start) : null,
        to: end ? this.endOfDay(end) : null,
      });
    });

    // New audit entries appear live (e.g. another admin just changed a role).
    this.realtime
      .entityChanges$('audit-logs')
      .pipe(debounceTime(500), takeUntilDestroyed())
      .subscribe(() => {
        this.list.load();
        this.loadActions();
      });
  }

  /** The API sends UTC timestamps without a zone suffix; make the browser convert them to local time. */
  protected utc(value: string): string {
    return /Z|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`;
  }

  protected refresh(): void {
    this.list.load();
    this.loadActions();
  }

  protected severity(action: string): TagSeverity {
    if (/(Deleted|Removed|Deactivated|Failed)$/.test(action)) return 'danger';
    if (/(Created|Succeeded|Activated|Assigned)$/.test(action)) return 'success';
    if (/(Updated|PasswordReset)$/.test(action)) return 'warn';
    return 'info';
  }

  private loadActions(): void {
    this.auditLogApi
      .getActions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (actions) =>
          this.actionOptions.set([
            { label: 'All actions', value: null },
            ...actions.map((a) => ({ label: a, value: a })),
          ]),
        error: () => undefined,
      });
  }
  private startOfDay(d: Date): string {
    const x = new Date(d);
    x.setHours(0, 0, 0, 0);
    return x.toISOString();
  }
  private endOfDay(d: Date): string {
    const x = new Date(d);
    x.setHours(23, 59, 59, 999);
    return x.toISOString();
  }
}
