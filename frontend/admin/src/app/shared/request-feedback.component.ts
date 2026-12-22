import { Component, computed, input } from '@angular/core';
import { MessageModule } from 'primeng/message';
import { ApiFailure } from '../core/http/api-error';

@Component({
  selector: 'app-request-feedback',
  imports: [MessageModule],
  template: `
    @if (failure(); as error) {
      <p-message severity="error" role="alert"
        >{{ error.message }}
        @if (fields().length) {
          <ul>
            @for (field of fields(); track field.key) {
              <li>{{ field.label }}: {{ field.messages.join('، ') }}</li>
            }
          </ul>
        }
      </p-message>
    }
    @if (notice()) {
      <p-message severity="success" role="status">{{ notice() }}</p-message>
    }
  `,
  styles:
    ':host {display:block;margin-block:1rem} ul {margin-block:.5rem 0;padding-inline-start:1.5rem}',
})
export class RequestFeedbackComponent {
  readonly failure = input<ApiFailure | null>(null);
  readonly notice = input('');
  private readonly labels: Record<string, string> = {
    name: 'الاسم',
    displayorder: 'ترتيب العرض',
    fullname: 'الاسم الكامل',
    fathername: 'اسم الأب',
    mothername: 'اسم الأم',
    birthyear: 'سنة الميلاد',
    country: 'البلد',
    educationlevelid: 'التحصيل الدراسي',
    gender: 'الجنس',
    relationshipconfirmed: 'تأكيد العلاقة',
    membershipid: 'فترة العضوية',
    linkid: 'فترة ربط الولي',
    enrollmentid: 'فترة التسجيل',
    expectedenrollmentid: 'التسجيل الحالي',
    circleid: 'الحلقة',
    targetcircleid: 'الحلقة المستهدفة',
    teacherid: 'المعلم',
    levelid: 'المستوى',
    schedules: 'المواعيد',
    juznumber: 'الجزء',
    frompage: 'من صفحة',
    topage: 'إلى صفحة',
    recitationat: 'وقت التسميع',
    revisionat: 'وقت المراجعة',
    duedate: 'تاريخ الاستحقاق',
    description: 'الوصف',
    address: 'العنوان',
    phonenumber: 'الهاتف',
    username: 'اسم المستخدم',
    password: 'كلمة المرور',
    newpassword: 'كلمة المرور الجديدة',
    version: 'نسخة البيانات',
    userid: 'المدير',
  };
  protected readonly fields = computed(() =>
    Object.entries(this.failure()?.fieldErrors ?? {}).map(([key, messages]) => ({
      key,
      messages,
      label: this.labels[key.toLowerCase()] ?? 'بيانات الطلب',
    })),
  );
}
