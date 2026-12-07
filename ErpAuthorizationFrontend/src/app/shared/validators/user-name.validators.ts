import { AbstractControl, ValidatorFn, Validators } from '@angular/forms';

/**
 * Same rules as the API (UserInputValidator.ValidateUserName):
 * 3-150 characters, only letters, digits and . _ @ -
 */
export const USER_NAME_MIN_LENGTH = 3;
export const USER_NAME_MAX_LENGTH = 150;
export const USER_NAME_PATTERN = /^[A-Za-z0-9_.@-]+$/;

/**
 * The API trims the user name before validating it, so leading/trailing spaces are allowed here
 * and the length is checked on the trimmed value.
 */
const trimmedUserName: ValidatorFn = (control: AbstractControl) => {
  const value = ((control.value ?? '') as string).trim();

  if (!value) {
    return null; // `required` reports the empty case
  }

  if (value.length < USER_NAME_MIN_LENGTH) {
    return { userNameTooShort: true };
  }

  if (value.length > USER_NAME_MAX_LENGTH) {
    return { userNameTooLong: true };
  }

  if (!USER_NAME_PATTERN.test(value)) {
    return { userNameCharacters: true };
  }

  return null;
};

/** All validators of a user name field. */
export const userNameValidators: ValidatorFn[] = [Validators.required, trimmedUserName];

/** Error text for a user name control, or null when there is nothing to show. */
export function userNameErrorText(control: AbstractControl): string | null {
  if (!control.touched || !control.errors) {
    return null;
  }

  if (control.hasError('required')) {
    return 'User name is required.';
  }
  if (control.hasError('userNameTooShort')) {
    return `At least ${USER_NAME_MIN_LENGTH} characters.`;
  }
  if (control.hasError('userNameTooLong')) {
    return `At most ${USER_NAME_MAX_LENGTH} characters.`;
  }
  if (control.hasError('userNameCharacters')) {
    return 'Use only letters, digits and . _ @ - (no spaces).';
  }

  return null;
}
