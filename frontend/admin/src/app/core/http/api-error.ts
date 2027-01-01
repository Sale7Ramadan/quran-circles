import { HttpErrorResponse } from '@angular/common/http';
import { AuthFlowError } from '../auth/auth.models';

export interface ApiFailure {
  status: number;
  message: string;
  fieldErrors: Readonly<Record<string, readonly string[]>>;
  retryAt: number | null;
}

// Only the API's field messages are consumed; never render raw detail, HTML or stack traces.
export function apiFailure(error: unknown, now = Date.now()): ApiFailure {
  if (error instanceof AuthFlowError)
    return { status: 0, message: error.message, fieldErrors: {}, retryAt: null };
  if (!(error instanceof HttpErrorResponse))
    return { status: 0, message: 'تعذّر إكمال الطلب. حاول مجدداً.', fieldErrors: {}, retryAt: null };

  const messages: Record<number, string> = {
    0: 'تعذّر الاتصال. تحقّق من الشبكة ثم حاول مجدداً.',
    400: 'يرجى التحقق من البيانات المدخلة.',
    401: 'انتهت الجلسة. سجّل الدخول من جديد.',
    403: 'ليس لديك صلاحية لتنفيذ هذه العملية.',
    404: 'البيانات المطلوبة غير متاحة أو لم تعد ضمن صلاحيتك.',
    409: 'تغيّرت البيانات. أعد تحميلها وراجعها قبل المحاولة مجدداً.',
    429: 'طلبات كثيرة. انتظر المدة المحددة قبل المحاولة مجدداً.',
  };
  const fieldErrors: Record<string, readonly string[]> = {};
  if (error.status === 400 || error.status === 409) {
    const errors: unknown = error.error?.errors;
    if (errors && typeof errors === 'object' && !Array.isArray(errors)) {
      for (const [field, values] of Object.entries(errors).slice(0, 20)) {
        if (
          field.length > 100 ||
          ['__proto__', 'constructor', 'prototype'].includes(field) ||
          !Array.isArray(values)
        )
          continue;
        const safe = values
          .filter((value): value is string => typeof value === 'string')
          .slice(0, 5);
        if (safe.length) fieldErrors[field] = safe.map((value) => value.slice(0, 500));
      }
    }
  }
  let retryAt: number | null = null;
  if (error.status === 429) {
    const value = error.headers.get('Retry-After') ?? '';
    const delay = /^\d+$/.test(value) ? Number(value) * 1_000 : Date.parse(value) - now;
    retryAt = now + (Number.isFinite(delay) && delay > 0 ? Math.min(delay, 86_400_000) : 30_000);
  }
  return {
    status: error.status,
    message: messages[error.status] ?? 'تعذّر إكمال الطلب من الخادم. حاول مجدداً لاحقاً.',
    fieldErrors,
    retryAt,
  };
}
