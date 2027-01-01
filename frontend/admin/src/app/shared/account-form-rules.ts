import { ValidatorFn, Validators } from '@angular/forms';

export const userNameHint = 'من 3 إلى 50 محرفاً. اسم بسيط مثل ahmad يكفي.';
export const passwordHint = 'من 8 إلى 128 محرفاً، وفيها حرف ورقم على الأقل.';

const passwordComposition: ValidatorFn = ({ value }) => {
  if (typeof value !== 'string' || !value) return null;
  const length = Array.from(value).length;
  if (length < 8 || length > 128) {
    return { passwordLength: true };
  }
  return /\p{L}/u.test(value) && /\p{Nd}/u.test(value) ? null : { passwordComposition: true };
};

export const newPasswordValidators = [Validators.required, passwordComposition];
