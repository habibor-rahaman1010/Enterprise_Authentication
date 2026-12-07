import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';
import { AuthApi } from '../../../core/auth/auth-api.service';
import { ThemeToggleComponent } from '../../../shared/components/theme-toggle.component';
import {
  passwordErrorText,
  passwordsMatch,
  strongPassword,
} from '../../../shared/validators/password.validators';
import {
  userNameErrorText,
  userNameValidators,
} from '../../../shared/validators/user-name.validators';

@Component({
  selector: 'app-register',
  imports: [
    ReactiveFormsModule,
    Button,
    InputText,
    Password,
    Message,
    ThemeToggleComponent,
    RouterLink,
  ],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly api = inject(AuthApi);

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly passwordErrorText = passwordErrorText;
  protected readonly userNameErrorText = userNameErrorText;

  protected readonly form = this.fb.group(
    {
      userName: ['', userNameValidators],
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatch },
  );

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { userName, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.api.register({ userName: userName.trim(), password }).subscribe({
      next: (result) => {
        this.submitting.set(false);
        this.successMessage.set(result.message || 'Registration successful. You can now sign in.');
        this.form.reset();
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        if (err.status === 409)
          this.errorMessage.set(err.error?.message ?? 'This user name is already registered.');
        else if (err.status === 400)
          this.errorMessage.set(
            err.error?.message ?? 'Please check your information and try again.',
          );
        else if (err.status === 0)
          this.errorMessage.set('Cannot reach the server. Please try again.');
        else this.errorMessage.set(err.error?.message ?? 'Registration failed. Please try again.');
      },
    });
  }
}
