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
import { Textarea } from 'primeng/textarea';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { NotificationService } from '../../../core/services/notification.service';
import { PermissionMatrixComponent } from '../components/permission-matrix.component';
import { FormSkeletonComponent } from '../../../shared/components/form-skeleton.component';
import { RolesApi } from '../data-access/roles-api.service';
import { RolePermissionInput } from '../models/authorization.models';

@Component({
  selector: 'app-role-form',
  imports: [
    FormSkeletonComponent,
    ReactiveFormsModule,
    RouterLink,
    Button,
    InputText,
    Textarea,
    ToggleSwitch,
    PermissionMatrixComponent,
  ],
  templateUrl: './role-form.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoleFormComponent implements OnInit {
  /** Route param (withComponentInputBinding). Undefined on /roles/new. */
  readonly id = input<string>();

  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly rolesApi = inject(RolesApi);

  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly saving = signal(false);

  protected readonly form = this.fb.group({
    roleCode: [
      '',
      [Validators.required, Validators.maxLength(100), Validators.pattern(/^[A-Za-z0-9_.-]+$/)],
    ],
    roleName: ['', [Validators.required, Validators.maxLength(150)]],
    description: ['', [Validators.maxLength(500)]],
    isActive: [true],
    permissions: [[] as RolePermissionInput[]],
  });

  protected get isEdit(): boolean {
    return !!this.id();
  }

  ngOnInit(): void {
    const id = this.id();
    if (!id) return;
    this.form.controls.roleCode.disable(); // the code is immutable after creation
    this.loading.set(true);
    this.rolesApi
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (role) => {
          this.form.patchValue({
            roleCode: role.roleCode,
            roleName: role.roleName,
            description: role.description ?? '',
            isActive: role.isActive,
            permissions: role.permissions.map((p) => ({
              permissionId: p.permissionId,
              dataScope: p.dataScope,
            })),
          });
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          void this.router.navigate(['/authorization/roles']);
        },
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const description = v.description.trim() || null;
    this.saving.set(true);

    const request$: Observable<unknown> = this.isEdit
      ? this.rolesApi.update(this.id()!, {
          roleName: v.roleName.trim(),
          description,
          isActive: v.isActive,
          permissions: v.permissions,
        })
      : this.rolesApi.create({
          roleCode: v.roleCode.trim(),
          roleName: v.roleName.trim(),
          description,
          permissions: v.permissions,
        });

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.notify.success(this.isEdit ? 'Role updated' : 'Role created');
        void this.router.navigate(['/authorization/roles']);
      },
      error: () => this.saving.set(false),
    });
  }
}
