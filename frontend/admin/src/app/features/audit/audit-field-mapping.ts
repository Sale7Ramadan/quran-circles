import { recitationRatings } from '../education/education.models';
import type { AuditDetails } from './audit.models';

export const actions: Partial<Record<number, string>> = {
  1: 'تهيئة مدير النظام',
  2: 'تغيير كلمة المرور',
  3: 'إعادة تعيين كلمة المرور',
  4: 'تفعيل حساب',
  5: 'إيقاف حساب',
  6: 'إنشاء جامع',
  7: 'تعديل جامع',
  8: 'تفعيل جامع',
  9: 'إيقاف جامع',
  10: 'إنشاء حساب مدير جامع',
  11: 'تعديل حساب مدير جامع',
  12: 'تعيين مدير جامع',
  13: 'إنهاء تعيين مدير جامع',
  14: 'إضافة تحصيل دراسي',
  15: 'تعديل تحصيل دراسي',
  16: 'تفعيل تحصيل دراسي',
  17: 'إيقاف تحصيل دراسي',
  18: 'حذف تحصيل دراسي',
  19: 'إضافة معلم',
  20: 'تعديل معلم',
  21: 'ربط معلم بجامع',
  22: 'إنهاء عضوية معلم',
  23: 'تغيير رقم الهاتف',
  24: 'إضافة طالب',
  25: 'تعديل طالب',
  26: 'إنهاء عضوية طالب',
  27: 'إعادة تسجيل طالب',
  28: 'إضافة ولي أمر',
  29: 'تعديل ولي أمر',
  30: 'ربط ولي أمر بطالب',
  31: 'إنهاء ربط ولي أمر',
  32: 'إنشاء مستوى حلقة',
  33: 'تعديل مستوى حلقة',
  34: 'تفعيل مستوى حلقة',
  35: 'إيقاف مستوى حلقة',
  36: 'حذف مستوى حلقة',
  37: 'إنشاء حلقة',
  38: 'تعديل حلقة',
  39: 'تفعيل حلقة',
  40: 'إيقاف حلقة',
  41: 'حذف حلقة',
  42: 'تعيين معلم لحلقة',
  43: 'إنهاء تعيين معلم',
  44: 'تعديل مواعيد حلقة',
  45: 'تسجيل طالب بحلقة',
  46: 'إنهاء تسجيل طالب بحلقة',
  47: 'نقل طالب',
  48: 'إضافة تسميع',
  49: 'تعديل تسميع',
  50: 'حذف تسميع',
  51: 'إضافة مراجعة',
  52: 'تعديل مراجعة',
  53: 'حذف مراجعة',
  54: 'إضافة واجب',
  55: 'تعديل واجب',
  56: 'حذف واجب',
  57: 'فتح جلسة حضور',
  58: 'تسجيل حضور',
  59: 'تعديل حضور',
  60: 'حذف حضور',
  61: 'إضافة اختبار',
  62: 'تعديل اختبار',
  63: 'حذف اختبار',
  64: 'إنشاء تصنيف',
  65: 'تعديل تصنيف',
  66: 'حذف تصنيف',
  67: 'إنشاء مادة',
  68: 'تعديل مادة',
  69: 'حذف مادة',
  70: 'نشر مادة',
  71: 'إلغاء نشر مادة',
  72: 'إضافة قسم',
  73: 'تعديل قسم',
  74: 'حذف قسم',
  75: 'ترتيب الأقسام',
  76: 'تغيير صورة التصنيف',
  77: 'تغيير الغلاف',
  78: 'رفع مرفق',
  79: 'حذف مرفق',
  80: 'ترتيب المرفقات',
  81: 'تسجيل حضور المعلّم',
};
const fields: Record<string, string> = {
  name: 'الاسم',
  fullName: 'الاسم الكامل',
  governorate: 'المحافظة',
  userName: 'اسم المستخدم',
  role: 'الدور',
  isActive: 'حالة التفعيل',
  source: 'المصدر',
  address: 'العنوان',
  description: 'الوصف',
  hasLogo: 'وجود شعار',
  logoAction: 'تغيير الشعار',
  userId: 'معرّف الحساب',
  assignedAt: 'تاريخ التعيين',
  endedAt: 'تاريخ الانتهاء',
  displayOrder: 'الترتيب',
  gender: 'الجنس',
  membershipId: 'معرّف العضوية',
  joinedAt: 'تاريخ الانضمام',
  hasPhoto: 'وجود صورة',
  photoAction: 'تغيير الصورة',
  teacherId: 'معرّف المعلم',
  endedByUserId: 'أنهى العضوية',
  birthYear: 'سنة الميلاد',
  country: 'البلد',
  educationLevelId: 'معرّف التحصيل الدراسي',
  status: 'الحالة',
  previousMembershipId: 'العضوية السابقة',
  studentId: 'معرّف الطالب',
  linkId: 'معرّف الربط',
  linkedAt: 'تاريخ الربط',
  guardianId: 'معرّف ولي الأمر',
  levelId: 'معرّف المستوى',
  schedules: 'المواعيد',
  reason: 'السبب',
  circleId: 'معرّف الحلقة',
  teacherMosqueId: 'عضوية المعلم',
  enrolledAt: 'تاريخ التسجيل',
  enrollmentId: 'معرّف التسجيل',
  previousEnrollmentId: 'التسجيل السابق',
  sourceEndedAt: 'انتهاء التسجيل السابق',
  assignmentId: 'معرّف التعيين',
  rating: 'تقييم التسميع',
  recitationAt: 'وقت التسميع',
  juzNumber: 'الجزء',
  fromPage: 'من صفحة',
  toPage: 'إلى صفحة',
  memorizationText: 'نص الحفظ',
  recitationText: 'نص التسميع',
  notes: 'الملاحظات',
  revisionAt: 'وقت المراجعة',
  revisionText: 'نص المراجعة',
  createdAt: 'وقت الإنشاء',
  dueDate: 'تاريخ الاستحقاق',
  deletedAt: 'وقت الحذف',
  circleTeacherId: 'تعيين المعلم',
  sessionDate: 'تاريخ الجلسة',
  startTime: 'البداية',
  endTime: 'النهاية',
  studentEnrollmentId: 'تسجيل الطالب',
  circleSessionId: 'جلسة الحضور',
  title: 'العنوان',
  examinationAt: 'وقت الاختبار',
  result: 'نتيجة الاختبار',
  questions: 'الأسئلة',
  categoryId: 'التصنيف',
  isPublished: 'حالة النشر',
  contentId: 'المادة',
  body: 'المحتوى',
  sectionIds: 'ترتيب الأقسام',
  hasImage: 'وجود صورة',
  id: 'المعرّف',
  sectionId: 'القسم',
  fileType: 'نوع الملف',
  fileSizeBytes: 'حجم الملف بالبايت',
  attachmentIds: 'ترتيب المرفقات',
  dayOfWeek: 'اليوم',
  questionNumber: 'رقم السؤال',
  questionText: 'نص السؤال',
  maxScore: 'العلامة العظمى',
  obtainedScore: 'العلامة المستحقة',
};
const status: Record<string, Record<string, string>> = {
  AttendanceRecord: { 1: 'حاضر', 2: 'غائب', 3: 'غائب بعذر' },
  StudentMosqueMembership: { 1: 'نشطة', 2: 'منتهية' },
  Student: { 1: 'نشطة', 2: 'منتهية' },
};
const labels: Record<string, Record<string, string>> = {
  gender: { 1: 'ذكر', 2: 'أنثى' },
  rating: recitationRatings,
  result: { 1: 'ناجح', 2: 'راسب' },
  fileType: { audio: 'صوت', image: 'صورة' },
  role: { SuperAdmin: 'مدير النظام', MosqueAdmin: 'مدير جامع' },
  source: { LocalBootstrap: 'التهيئة المحلية' },
  dayOfWeek: {
    0: 'السبت',
    1: 'الأحد',
    2: 'الاثنين',
    3: 'الثلاثاء',
    4: 'الأربعاء',
    5: 'الخميس',
    6: 'الجمعة',
  },
  reason: {
    SchedulesRemoved: 'إزالة المواعيد',
    TeacherMembershipEnded: 'انتهاء عضوية المعلم',
    TeacherAccountDeactivated: 'إيقاف حساب المعلم',
    TeacherRemoved: 'إزالة المعلم',
    TeacherReplaced: 'تبديل المعلم',
    StudentMembershipEnded: 'انتهاء عضوية الطالب',
    EnrollmentEnded: 'انتهاء التسجيل',
  },
};
const media: Record<string, string> = { add: 'إضافة', replace: 'استبدال', remove: 'إزالة' };
const dateTime = new Intl.DateTimeFormat('ar-SY-u-nu-latn', {
  timeZone: 'Asia/Damascus',
  year: 'numeric',
  month: 'short',
  day: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});
export function localTime(value: string) {
  return dateTime.format(new Date(value)).replace(/\s([صم])$/, '\u00a0$1');
}
function format(entity: string, key: string, value: unknown): string {
  if (value === undefined) return '—';
  if (value === null || value === '') return 'فارغ';
  if (typeof value === 'boolean') {
    if (key === 'isActive') return value ? 'فعّال' : 'موقوف';
    if (key === 'isPublished') return value ? 'منشور' : 'مسودة';
    return value ? 'نعم' : 'لا';
  }
  if (Array.isArray(value)) return value.map((x) => format(entity, key, x)).join('\n') || 'لا يوجد';
  if (typeof value === 'object')
    return Object.entries(value)
      .filter(([, v]) => v !== null)
      .map(([k, v]) => (fields[k] ?? k) + ' ' + format(entity, k, v))
      .join(' · ');
  const raw = String(value);
  if (key.endsWith('At') && raw.includes('T') && Number.isFinite(Date.parse(raw)))
    return localTime(raw);
  const codes =
    key === 'status'
      ? status[entity]
      : key === 'photoAction' || key === 'logoAction'
        ? media
        : labels[key];
  return codes && Object.hasOwn(codes, raw) ? codes[raw] : raw;
}

function equal(a: unknown, b: unknown): boolean {
  if (a === b) return true;
  if (
    !a ||
    !b ||
    typeof a !== 'object' ||
    typeof b !== 'object' ||
    Array.isArray(a) !== Array.isArray(b)
  )
    return false;
  return (
    Object.keys(a).length === Object.keys(b).length &&
    Object.entries(a).every(
      ([k, v]) => Object.hasOwn(b, k) && equal(v, (b as Record<string, unknown>)[k]),
    )
  );
}

export function differences(details: AuditDetails) {
  const before = details.oldValues ?? {},
    after = details.newValues ?? {},
    entity = details.entry.entityType;
  const keys = new Set([...Object.keys(before), ...Object.keys(after)]);
  return [...keys]
    .filter((k) => !equal(before[k], after[k]))
    .map((key) => ({
      key,
      label:
        key === 'status'
          ? entity === 'AttendanceRecord'
            ? 'حالة الحضور'
            : 'حالة العضوية'
          : (fields[key] ?? key),
      before: format(entity, key, before[key]),
      after: format(entity, key, after[key]),
    }));
}
