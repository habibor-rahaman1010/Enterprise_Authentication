import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  model,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Password } from 'primeng/password';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { AuthStore } from '../../../core/auth/auth.store';
import { Permissions } from '../../../core/auth/permissions';
import { NotificationService } from '../../../core/services/notification.service';
import {
  passwordErrorText,
  passwordsMatch,
  strongPassword,
} from '../../../shared/validators/password.validators';
import {
  userNameErrorText,
  userNameValidators,
} from '../../../shared/validators/user-name.validators';
import { RoleGroupsApi } from '../data-access/role-groups-api.service';
import { RolesApi } from '../data-access/roles-api.service';
import { UsersApi } from '../data-access/users-api.service';
import { RoleGroupListItem, RoleListItem } from '../models/authorization.models';

type AccessType = 'none' | 'role' | 'group';

@Component({
  selector: 'app-user-create-dialog',
  imports: [ReactiveFormsModule, Dialog, Button, InputText, Password, Select, SelectButton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './user-create-dialog.component.html',
})
export class UserCreateDialogComponent {
  readonly visible = model(false);
  readonly saved = output<void>();

  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly rolesApi = inject(RolesApi);
  private readonly roleGroupsApi = inject(RoleGroupsApi);
  private readonly usersApi = inject(UsersApi);

  private readonly auth = inject(AuthStore);
  private readonly notify = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly roles = signal<RoleListItem[]>([]);
  protected readonly groups = signal<RoleGroupListItem[]>([]);
  protected readonly busy = signal(false);

  /** Assigning access needs the assignment permission (the API enforces it too); lists need their own list permission. */
  protected readonly typeOptions = computed(() => {
    const options: { label: string; value: AccessType }[] = [{ label: 'No access', value: 'none' }];
    if (this.auth.can(Permissions.UserAssignmentManage) && this.auth.can(Permissions.RoleList))
      options.push({ label: 'Role', value: 'role' });
    if (this.auth.can(Permissions.UserAssignmentManage) && this.auth.can(Permissions.RoleGroupList))
      options.push({ label: 'Role group', value: 'group' });
    return options;
  });

  protected readonly userNameErrorText = userNameErrorText;

  protected readonly form = this.fb.group(
    {
      userName: ['', userNameValidators],
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
      accessType: ['none' as AccessType],
      roleId: [''],
      roleGroupId: [''],
    },
    { validators: [passwordsMatch] },
  );

  protected passwordError(): string | null {
    return passwordErrorText(this.form.controls.password);
  }

  constructor() {
    this.form.controls.accessType.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((type) => this.applyType(type));

    effect(() => {
      if (!this.visible()) return;
      this.form.reset({ accessType: 'none' });
      this.applyType('none');
      if (this.typeOptions().some((o) => o.value === 'role'))
        this.rolesApi
          .getAllActive()
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((r) => this.roles.set(r));
      if (this.typeOptions().some((o) => o.value === 'group'))
        this.roleGroupsApi
          .getAllActive()
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((g) => this.groups.set(g));
    });
  }

  private applyType(type: AccessType): void {
    const { roleId, roleGroupId } = this.form.controls;
    roleId.setValidators(type === 'role' ? Validators.required : null);
    roleGroupId.setValidators(type === 'group' ? Validators.required : null);
    roleId.updateValueAndValidity({ emitEvent: false });
    roleGroupId.updateValueAndValidity({ emitEvent: false });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.busy.set(true);
    this.usersApi
      .create({
        userName: v.userName.trim(),
        password: v.password,
        roleId: v.accessType === 'role' ? v.roleId : null,
        roleGroupId: v.accessType === 'group' ? v.roleGroupId : null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.notify.success('User created', `${v.userName.trim()} can sign in now.`);
          this.visible.set(false);
          this.saved.emit();
        },
        error: () => this.busy.set(false), // 409 duplicate / 400 validation -> toast from the error interceptor
      });
  }
}
