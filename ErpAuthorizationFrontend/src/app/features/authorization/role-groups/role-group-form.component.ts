import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { MultiSelect } from 'primeng/multiselect';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { NotificationService } from '../../../core/services/notification.service';
import { FormSkeletonComponent } from '../../../shared/components/form-skeleton.component';
import { RoleGroupsApi } from '../data-access/role-groups-api.service';
import { RolesApi } from '../data-access/roles-api.service';
import { RoleListItem } from '../models/authorization.models';

@Component({
  selector: 'app-role-group-form',
  imports: [
    FormSkeletonComponent,
    ReactiveFormsModule,
    RouterLink,
    Button,
    InputText,
    MultiSelect,
    ToggleSwitch,
  ],
  templateUrl: './role-group-form.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoleGroupFormComponent implements OnInit {
  readonly id = input<string>();

  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly rolesApi = inject(RolesApi);
  private readonly roleGroupsApi = inject(RoleGroupsApi);

  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly roles = signal<RoleListItem[]>([]);

  protected readonly form = this.fb.group({
    groupCode: [
      '',
      [Validators.required, Validators.maxLength(100), Validators.pattern(/^[A-Za-z0-9_.-]+$/)],
    ],
    groupName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
    roleIds: [[] as string[], [Validators.required, Validators.minLength(1)]],
  });

  protected get isEdit(): boolean {
    return !!this.id();
  }

  ngOnInit(): void {
    this.rolesApi
      .getAllActive()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((roles) => this.roles.set(roles));

    const id = this.id();
    if (!id) return;
    this.form.controls.groupCode.disable();
    this.loading.set(true);
    this.roleGroupsApi
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (g) => {
          this.form.patchValue({
            groupCode: g.groupCode,
            groupName: g.groupName,
            isActive: g.isActive,
            roleIds: g.roleIds,
          });
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          void this.router.navigate(['/authorization/role-groups']);
        },
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.saving.set(true);
    const request$: Observable<unknown> = this.isEdit
      ? this.roleGroupsApi.update(this.id()!, {
          groupName: v.groupName.trim(),
          isActive: v.isActive,
          roleIds: v.roleIds,
        })
      : this.roleGroupsApi.create({
          groupCode: v.groupCode.trim(),
          groupName: v.groupName.trim(),
          roleIds: v.roleIds,
        });

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.notify.success(this.isEdit ? 'Role group updated' : 'Role group created');
        void this.router.navigate(['/authorization/role-groups']);
      },
      error: () => this.saving.set(false),
    });
  }
}
