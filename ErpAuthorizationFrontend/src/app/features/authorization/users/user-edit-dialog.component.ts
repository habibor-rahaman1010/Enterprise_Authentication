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
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { Password } from 'primeng/password';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { AuthStore } from '../../../core/auth/auth.store';
import { Permissions } from '../../../core/auth/permissions';
import { NotificationService } from '../../../core/services/notification.service';
import {
  passwordErrorText,
  passwordsMatch,
  strongPassword,
} from '../../../shared/validators/password.validators';
import { UsersApi } from '../data-access/users-api.service';
import { UserListItem } from '../models/authorization.models';

@Component({
  selector: 'app-user-edit-dialog',
  imports: [ReactiveFormsModule, Dialog, Button, Password, ToggleSwitch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './user-edit-dialog.component.html',
})
export class UserEditDialogComponent {
  readonly user = input<UserListItem | null>(null);
  readonly visible = model(false);
  readonly saved = output<void>();

  protected readonly auth = inject(AuthStore);
  protected readonly Permissions = Permissions;
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly usersApi = inject(UsersApi);

  private readonly notify = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly busyStatus = signal(false);
  protected readonly busyPassword = signal(false);

  protected readonly statusForm = this.fb.group({ isActive: [true] });
  protected readonly passwordForm = this.fb.group(
    {
      newPassword: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [passwordsMatch] },
  );

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      const user = this.user();
      if (!user) return;
      this.statusForm.reset({ isActive: user.isActive });
      this.passwordForm.reset();
    });
  }

  protected isSelf(): boolean {
    return this.user()?.id === this.auth.user()?.userId;
  }
  protected passwordError(): string | null {
    return passwordErrorText(this.passwordForm.controls.newPassword);
  }

  protected saveStatus(): void {
    const user = this.user();
    if (!user || this.isSelf()) return;
    this.busyStatus.set(true);
    this.usersApi
      .setActive(user.id, this.statusForm.getRawValue().isActive)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busyStatus.set(false);
          this.notify.success('User updated');
          this.visible.set(false);
          this.saved.emit();
        },
        error: () => this.busyStatus.set(false),
      });
  }

  protected resetPassword(): void {
    const user = this.user();
    if (!user) return;
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }
    this.busyPassword.set(true);
    this.usersApi
      .resetPassword(user.id, this.passwordForm.getRawValue().newPassword)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busyPassword.set(false);
          this.notify.success('Password reset', `${user.userName} must sign in again.`);
          this.visible.set(false);
          this.saved.emit();
        },
        error: () => this.busyPassword.set(false),
      });
  }
}
