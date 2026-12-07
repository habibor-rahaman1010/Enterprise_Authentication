import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Same rule as the API (UserInputValidator): 8-128 chars with an upper-case letter, a lower-case letter and a digit. */
export const strongPassword: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const v = (control.value ?? '') as string;
  if (!v) return null; // let `required` report the empty case
  if (v.length < 8) return { minLength: true };
  if (v.length > 128) return { maxLength: true };
  // Unicode classes, like .NET char.IsUpper / IsLower / IsDigit on the server (so "Ä" counts as upper-case).
  const hasUpper = /\p{Lu}/u.test(v);
  const hasLower = /\p{Ll}/u.test(v);
  const hasDigit = /\p{Nd}/u.test(v);
  return hasUpper && hasLower && hasDigit ? null : { weak: true };
};

/** Group-level validator: `password` and `confirmPassword` controls must match. */
export const passwordsMatch: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const password = group.get('password')?.value ?? group.get('newPassword')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return password && confirm && password !== confirm ? { mismatch: true } : null;
};

export function passwordErrorText(control: AbstractControl): string | null {
  if (!control.touched || !control.errors) return null;
  if (control.hasError('required')) return 'Password is required.';
  if (control.hasError('minLength')) return 'At least 8 characters.';
  if (control.hasError('maxLength')) return 'At most 128 characters.';
  if (control.hasError('weak')) return 'Use an upper-case letter, a lower-case letter and a digit.';
  return null;
}
