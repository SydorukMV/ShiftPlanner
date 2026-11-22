import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const onTheHourValidator: ValidatorFn = (control: AbstractControl<string>): ValidationErrors | null => {
  const value = control.value;
  if (!value) {
    return null;
  }
  return value.length >= 16 && value.slice(14, 16) === '00' ? null : { onTheHour: true };
};
