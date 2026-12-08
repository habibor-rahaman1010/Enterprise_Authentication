import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  forwardRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Checkbox } from 'primeng/checkbox';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { SkeletonCellComponent } from '../../../shared/components/skeleton-cell.component';
import { MAX_SKELETON_ROWS, skeletonRowsFor } from '../../../shared/utils/paged-list';
import { PermissionsApi } from '../data-access/permissions-api.service';
import {
  DATA_SCOPES,
  DataScope,
  PermissionListItem,
  RolePermissionInput,
} from '../models/authorization.models';

/**
 * Reusable form control: pick permissions + a data scope for each.
 * Value = RolePermissionInput[]  ->  works with formControlName / formControl.
 */
@Component({
  selector: 'app-permission-matrix',
  imports: [
    FormsModule,
    TableModule,
    Checkbox,
    Select,
    InputText,
    IconField,
    InputIcon,
    SkeletonCellComponent,
  ],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => PermissionMatrixComponent),
      multi: true,
    },
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './permission-matrix.component.html',
})
export class PermissionMatrixComponent implements ControlValueAccessor {
  private readonly permissionsApi = inject(PermissionsApi);

  protected readonly scopes: DataScope[] = [...DATA_SCOPES];
  /** Set by the parent while the value to edit is still loading (e.g. the role on the edit page). */
  readonly pending = input(false);

  protected readonly loading = signal(true);
  /** Show the skeleton while the permission catalog or the parent's record is loading. */
  protected readonly busy = computed(() => this.loading() || this.pending());
  protected readonly skeletonRows = skeletonRowsFor(MAX_SKELETON_ROWS);
  protected readonly filter = signal('');
  protected readonly disabled = signal(false);
  private readonly all = signal<PermissionListItem[]>([]);
  /** permissionId -> data scope */
  private readonly selection = signal<ReadonlyMap<string, DataScope>>(new Map());

  protected readonly selectedCount = computed(() => this.selection().size);
  protected readonly visible = computed(() => {
    const term = this.filter().trim().toLowerCase();
    if (!term) return this.all();
    return this.all().filter((p) =>
      `${p.permissionKey} ${p.moduleName} ${p.resourceName} ${p.actionName}`
        .toLowerCase()
        .includes(term),
    );
  });
  protected readonly allVisibleSelected = computed(
    () => this.visible().length > 0 && this.visible().every((p) => this.selection().has(p.id)),
  );

  private onChange: (value: RolePermissionInput[]) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  constructor() {
    this.permissionsApi
      .getAll()
      .pipe(takeUntilDestroyed(inject(DestroyRef)))
      .subscribe({
        next: (items) => {
          this.all.set(items);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  protected isSelected(id: string): boolean {
    return this.selection().has(id);
  }
  protected scopeOf(id: string): DataScope | null {
    return this.selection().get(id) ?? null;
  }

  protected toggle(id: string, checked: boolean): void {
    const next = new Map(this.selection());
    if (checked) next.set(id, next.get(id) ?? 'Own');
    else next.delete(id);
    this.commit(next);
  }
  protected toggleAllVisible(checked: boolean): void {
    const next = new Map(this.selection());
    for (const p of this.visible()) {
      if (checked) next.set(p.id, next.get(p.id) ?? 'Own');
      else next.delete(p.id);
    }
    this.commit(next);
  }
  protected setScope(id: string, scope: DataScope): void {
    if (!this.selection().has(id)) return;
    this.commit(new Map(this.selection()).set(id, scope));
  }

  private commit(next: Map<string, DataScope>): void {
    this.selection.set(next);
    this.onChange([...next].map(([permissionId, dataScope]) => ({ permissionId, dataScope })));
    this.onTouched();
  }

  // ---- ControlValueAccessor ----
  writeValue(value: RolePermissionInput[] | null): void {
    this.selection.set(new Map((value ?? []).map((v) => [v.permissionId, v.dataScope] as const)));
  }
  registerOnChange(fn: (value: RolePermissionInput[]) => void): void {
    this.onChange = fn;
  }
  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }
  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }
}
