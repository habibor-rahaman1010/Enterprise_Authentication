import { FormControl } from '@angular/forms';
import { describe, expect, it } from 'vitest';
import { strongPassword } from './password.validators';
import { userNameValidators } from './user-name.validators';

// These cases mirror the API rules in UserInputValidator (ErpAuthorization.Application),
// so the form rejects exactly what the server would reject.

const userNameIsValid = (value: string) => new FormControl(value, userNameValidators).valid;
const passwordIsValid = (value: string) => new FormControl(value, strongPassword).valid;

describe('user name validators (same rules as the API)', () => {
  it('accepts 3-150 letters, digits and . _ @ -', () => {
    expect(userNameIsValid('abc')).toBe(true);
    expect(userNameIsValid('john.doe_1@corp-x')).toBe(true);
    expect(userNameIsValid('a'.repeat(150))).toBe(true);
  });

  it('checks the trimmed value, like the API', () => {
    expect(userNameIsValid('  abc  ')).toBe(true);
    expect(userNameIsValid('  ab  ')).toBe(false);
  });

  it('rejects names the API rejects', () => {
    expect(userNameIsValid('')).toBe(false);
    expect(userNameIsValid('ab')).toBe(false);
    expect(userNameIsValid('a'.repeat(151))).toBe(false);
    expect(userNameIsValid('john doe')).toBe(false);
    expect(userNameIsValid('john#doe')).toBe(false);
  });
});

describe('strongPassword (same rules as the API)', () => {
  it('needs 8-128 chars with upper, lower and digit', () => {
    expect(passwordIsValid('Abcdefg1')).toBe(true);
    expect(passwordIsValid('Abcdef1')).toBe(false);
    expect(passwordIsValid('abcdefg1')).toBe(false);
    expect(passwordIsValid('ABCDEFG1')).toBe(false);
    expect(passwordIsValid('Abcdefgh')).toBe(false);
    expect(passwordIsValid('Aa1' + 'x'.repeat(126))).toBe(false);
  });

  it('accepts non-English letters, like .NET char.IsUpper / IsLower', () => {
    expect(passwordIsValid('Äbcdefg1')).toBe(true);
    expect(passwordIsValid('ÄÖÜéééé1')).toBe(true);
  });
});
