import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../../core/auth/auth.store';
import { ThemeToggleComponent } from '../../../shared/components/theme-toggle.component';

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    Button,
    InputText,
    Password,
    Message,
    ThemeToggleComponent,
    RouterLink,
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  private readonly reasons: Record<string, { severity: 'warn' | 'info'; text: string }> = {
    expired: { severity: 'warn', text: 'Your session expired. Please sign in again.' },
    disabled: { severity: 'warn', text: 'Your account was disabled by an administrator.' },
    deleted: { severity: 'warn', text: 'Your account was removed by an administrator.' },
    'password-reset': {
      severity: 'info',
      text: 'Your password was reset by an administrator. Please sign in with the new password.',
    },
  };
  protected readonly notice =
    this.reasons[this.route.snapshot.queryParamMap.get('reason') ?? ''] ?? null;

  protected readonly form = this.fb.group({
    userName: ['', [Validators.required, Validators.maxLength(150)]],
    password: ['', [Validators.required]],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        // Only allow in-app relative redirects (prevents open-redirect).
        void this.router.navigateByUrl(
          returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : '/',
        );
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(
          err.status === 401
            ? (err.error?.message ?? 'Invalid credentials.')
            : err.status === 0
              ? 'Cannot reach the server.'
              : 'Sign in failed. Please try again.',
        );
      },
    });
  }
}
