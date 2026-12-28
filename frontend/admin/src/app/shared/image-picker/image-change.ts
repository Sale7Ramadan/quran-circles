import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { EMPTY, Observable, catchError, defer, map, of, switchMap } from 'rxjs';
import { apiFailure } from '../../core/http/api-error';

export type ImageChange = File | 'remove' | null;

export function changeImage<T>(
  http: HttpClient,
  path: string,
  version: string | number,
  change: File | 'remove',
) {
  const options = { headers: { 'X-Record-Version': String(version) }, timeout: 30_000 };
  if (change === 'remove') return http.delete<T>(path, options);
  const form = new FormData();
  form.append('file', change);
  return http.put<T>(path, form, options);
}

export function imageFailureMessage(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  switch (status) {
    case 400:
      return 'تعذّر قبول الصورة. اختر صورة ثابتة سليمة ضمن الأبعاد المسموحة.';
    case 413:
      return 'حجم الصورة أكبر من 5 ميغابايت.';
    case 415:
      return 'اختر صورة بصيغة JPG أو PNG أو WebP.';
    case 503:
      return 'خدمة فحص الصور غير متاحة مؤقتاً. تحقّق من الملف قبل المحاولة لاحقاً.';
    default:
      return status === 0 || status >= 500 || status === 408
        ? 'لم تتأكد نتيجة حفظ الصورة. أعد تحميل البيانات قبل المحاولة مجدداً.'
        : apiFailure(error).message;
  }
}

// Only catch failures of the second request. Never repeat a successful creation.
export function saveWithImage<T>(
  save: Observable<T>,
  change: ImageChange,
  current: () => boolean,
  apply: (record: T, change: File | 'remove') => Observable<T>,
) {
  return save.pipe(
    switchMap((record) => {
      if (!current()) return EMPTY;
      if (!change) return of({ record, failure: null });
      return defer(() => apply(record, change)).pipe(
        map((updated) => ({ record: updated, failure: null })),
        catchError((error: unknown) =>
          of({ record, failure: { error, message: imageFailureMessage(error) } }),
        ),
      );
    }),
  );
}
