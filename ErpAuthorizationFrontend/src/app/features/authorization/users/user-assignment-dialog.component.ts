import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { NotificationService } from '../../../core/services/notification.service';
import { RoleGroupsApi } from '../data-access/role-groups-api.service';
import { RolesApi } from '../data-access/roles-api.service';
import { UsersApi } from '../data-access/users-api.service';
import { RoleGroupListItem, RoleListItem, UserListItem } from '../models/authorization.models';

type AssignmentType = 'role' | 'group';

@Component({
  selector: 'app-user-assignment-dialog',
  imports: [ReactiveFormsModule, Dialog, Button, Select, SelectButton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './user-assignment-dialog.component.html',
})
export class UserAssignmentDialogComponent {
  readonly user = input<UserListItem | null>(null);
  readonly visible = model(false);
  readonly saved = output<void>();

  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly rolesApi = inject(RolesApi);
  private readonly roleGroupsApi = inject(RoleGroupsApi);
  private readonly usersApi = inject(UsersApi);

  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly typeOptions: { label: string; value: AssignmentType }[] = [
    { label: 'Role', value: 'role' },
    { label: 'Role group', value: 'group' },
  ];
  protected readonly roles = signal<RoleListItem[]>([]);
  protected readonly groups = signal<RoleGroupListItem[]>([]);
  protected readonly busy = signal(false);

  protected readonly form = this.fb.group({
    type: ['role' as AssignmentType],
    roleId: ['', Validators.required],
    roleGroupId: [''],
  });

  constructor() {
    // Switching the type swaps which select is required.
    this.form.controls.type.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((type) => this.applyType(type));

    // Every time the dialog opens: load fresh options and prefill from the user's current assignment.
    effect(() => {
      if (!this.visible()) return;
      const user = this.user();
      if (!user) return;
      this.rolesApi
        .getAllActive()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((r) => this.roles.set(r));
      this.roleGroupsApi
        .getAllActive()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((g) => this.groups.set(g));
      const type: AssignmentType = user.roleGroupId ? 'group' : 'role';
      this.form.reset({ type, roleId: user.roleId ?? '', roleGroupId: user.roleGroupId ?? '' });
      this.applyType(type);
    });
  }

  protected hasAssignment(): boolean {
    const u = this.user();
    return !!(u?.roleId || u?.roleGroupId);
  }

  private applyType(type: AssignmentType): void {
    const { roleId, roleGroupId } = this.form.controls;
    if (type === 'role') {
      roleId.setValidators(Validators.required);
      roleGroupId.clearValidators();
    } else {
      roleGroupId.setValidators(Validators.required);
      roleId.clearValidators();
    }
    roleId.updateValueAndValidity({ emitEvent: false });
    roleGroupId.updateValueAndValidity({ emitEvent: false });
  }

  protected save(): void {
    const user = this.user();
    if (!user) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.busy.set(true);
    this.usersApi
      .assignAccess(user.id, {
        roleId: v.type === 'role' ? v.roleId : null,
        roleGroupId: v.type === 'group' ? v.roleGroupId : null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.notify.success('Authorization updated', `${user.userName} now has the new access.`);
          this.visible.set(false);
          this.saved.emit();
        },
        error: () => this.busy.set(false),
      });
  }

  protected confirmRemove(): void {
    const user = this.user();
    if (!user) return;
    this.confirm.confirm({
      header: 'Remove access',
      icon: 'pi pi-exclamation-triangle',
      acceptButtonProps: { severity: 'danger', label: 'Remove' },
      rejectButtonProps: { severity: 'secondary', outlined: true, label: 'Cancel' },
      message: `${user.userName} will immediately lose all role-based permissions. Continue?`,
      accept: () => {
        this.busy.set(true);
        this.usersApi
          .removeAccess(user.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.busy.set(false);
              this.notify.success('Access removed');
              this.visible.set(false);
              this.saved.emit();
            },
            error: () => this.busy.set(false),
          });
      },
    });
  }
}
