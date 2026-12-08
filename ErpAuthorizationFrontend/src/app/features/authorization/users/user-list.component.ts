import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ConfirmationService } from 'primeng/api';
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
import { NotificationService } from '../../../core/services/notification.service';
import { SkeletonCellComponent } from '../../../shared/components/skeleton-cell.component';
import { pagedList } from '../../../shared/utils/paged-list';
import { UsersApi } from '../data-access/users-api.service';
import { UserListItem } from '../models/authorization.models';
import { STATUS_FILTER_OPTIONS } from '../models/status-filter';
import { UserAssignmentDialogComponent } from './user-assignment-dialog.component';
import { UserCreateDialogComponent } from './user-create-dialog.component';
import { UserEditDialogComponent } from './user-edit-dialog.component';

@Component({
  selector: 'app-user-list',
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
    UserAssignmentDialogComponent,
    UserCreateDialogComponent,
    UserEditDialogComponent,
  ],
  templateUrl: './user-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserListComponent {
  private readonly usersApi = inject(UsersApi);

  private readonly realtime = inject(AuthorizationRealtimeService);
  private readonly confirm = inject(ConfirmationService);
  private readonly notify = inject(NotificationService);
  protected readonly auth = inject(AuthStore);

  protected readonly Permissions = Permissions;
  protected readonly statusOptions = STATUS_FILTER_OPTIONS;
  protected readonly list = pagedList((q) => this.usersApi.getPage(q));
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<boolean | null>(null);

  protected readonly selected = signal<UserListItem | null>(null);
  protected readonly assignmentVisible = signal(false);
  protected readonly editVisible = signal(false);
  protected readonly createVisible = signal(false);

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => this.list.setFilters({ search }));
    this.status.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((isActive) => this.list.setFilters({ isActive }));
    this.realtime
      .entityChanges$('users')
      .pipe(debounceTime(250), takeUntilDestroyed())
      .subscribe(() => this.list.load());
  }

  protected isSelf(user: UserListItem): boolean {
    return user.id === this.auth.user()?.userId;
  }
  protected canEdit(): boolean {
    return this.auth.canAny([Permissions.UserUpdate, Permissions.UserResetPassword]);
  }

  protected openAssignment(user: UserListItem): void {
    this.selected.set(user);
    this.assignmentVisible.set(true);
  }
  protected openEdit(user: UserListItem): void {
    this.selected.set(user);
    this.editVisible.set(true);
  }

  protected confirmDelete(user: UserListItem): void {
    this.confirm.confirm({
      header: 'Delete user',
      icon: 'pi pi-exclamation-triangle',
      message: `Delete “${user.userName}” permanently? This cannot be undone. If you only want to block sign-in, deactivate the user instead.`,
      acceptButtonProps: { severity: 'danger', label: 'Delete' },
      rejectButtonProps: { severity: 'secondary', outlined: true, label: 'Cancel' },
      accept: () =>
        this.usersApi.delete(user.id).subscribe({
          next: () => {
            this.notify.success('User deleted', user.userName);
            this.list.load();
          },
          error: () => undefined,
        }),
    });
  }
}
