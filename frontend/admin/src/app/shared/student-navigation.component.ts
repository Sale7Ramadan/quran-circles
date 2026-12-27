import { Component, input } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-student-navigation',
  imports: [RouterLink, RouterLinkActive],
  template: `
    @if (studentId(); as id) {
      <nav class="record-navigation" aria-label="ملف الطالب">
        <a
          [routerLink]="['/students', id]"
          routerLinkActive="current"
          [routerLinkActiveOptions]="{ exact: true }"
          ariaCurrentWhenActive="page"
          >البيانات</a
        >
        <a
          [routerLink]="['/students', id, 'enrollments']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >التسجيل والنقل</a
        >
        <a
          [routerLink]="['/students', id, 'guardian']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >ولي الأمر</a
        >
        <a
          [routerLink]="['/students', id, 'education', 'recitations']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >التسميع</a
        >
        <a
          [routerLink]="['/students', id, 'education', 'revisions']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >المراجعة</a
        >
        <a
          [routerLink]="['/students', id, 'education', 'homeworks']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >الواجبات والملخص</a
        >
        <a
          [routerLink]="['/students', id, 'examinations']"
          routerLinkActive="current"
          ariaCurrentWhenActive="page"
          >الاختبارات</a
        >
      </nav>
    }
  `,
})
export class StudentNavigationComponent {
  readonly studentId = input<string | null | undefined>(null);
}
