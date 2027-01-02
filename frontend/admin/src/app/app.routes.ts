import { Routes } from '@angular/router';
import { administratorGuard, loginGuard, superAdministratorGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [loginGuard],
    title: 'تسجيل الدخول | حلقات القرآن',
    loadComponent: () =>
      import('./features/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'forbidden',
    title: 'غير مخول | حلقات القرآن',
    loadComponent: () =>
      import('./features/auth/forbidden/forbidden.component').then((m) => m.ForbiddenComponent),
  },
  {
    path: '',
    canMatch: [administratorGuard],
    loadComponent: () =>
      import('./layout/admin-layout/admin-layout.component').then((m) => m.AdminLayoutComponent),
    children: [
      {
        path: 'audit',
        title: 'سجل التدقيق | حلقات القرآن',
        loadComponent: () =>
          import('./features/audit/audit.component').then((m) => m.AuditComponent),
      },
      {
        path: 'reports/teacher-attendance',
        title: 'حضور المعلّمين | حلقات القرآن',
        loadComponent: () =>
          import('./features/teacher-attendance/teacher-attendance-report.component').then(
            (m) => m.TeacherAttendanceReportComponent,
          ),
      },
      {
        path: 'reports',
        title: 'التقارير | حلقات القرآن',
        loadComponent: () =>
          import('./features/reports/reports.component').then((m) => m.ReportsComponent),
      },
      {
        path: 'library',
        canMatch: [superAdministratorGuard],
        title: 'المكتبة التعليمية | حلقات القرآن',
        loadComponent: () =>
          import('./features/library/library.component').then((m) => m.LibraryComponent),
      },
      {
        path: 'circles/:id/attendance',
        title: 'حضور الحلقة | حلقات القرآن',
        loadComponent: () =>
          import('./features/attendance/circle-attendance.component').then(
            (m) => m.CircleAttendanceComponent,
          ),
      },
      { path: '', pathMatch: 'full', redirectTo: 'mosques' },
      {
        path: 'circles',
        title: 'الحلقات | حلقات القرآن',
        loadComponent: () =>
          import('./features/circles/circle-list.component').then((m) => m.CircleListComponent),
      },
      {
        path: 'circles/new',
        title: 'إنشاء حلقة | حلقات القرآن',
        loadComponent: () =>
          import('./features/circles/circle-editor.component').then((m) => m.CircleEditorComponent),
      },
      {
        path: 'circles/:id/students',
        title: 'طلاب الحلقة | حلقات القرآن',
        loadComponent: () =>
          import('./features/enrollments/circle-roster.component').then(
            (m) => m.CircleRosterComponent,
          ),
      },
      {
        path: 'circles/:id',
        title: 'إدارة الحلقة | حلقات القرآن',
        loadComponent: () =>
          import('./features/circles/circle-editor.component').then((m) => m.CircleEditorComponent),
      },
      {
        path: 'students/:id/enrollments',
        title: 'تسجيل الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/enrollments/student-enrollments.component').then(
            (m) => m.StudentEnrollmentsComponent,
          ),
      },
      {
        path: 'teachers/:id/circles',
        title: 'حلقات المعلم | حلقات القرآن',
        loadComponent: () =>
          import('./features/enrollments/teacher-circles.component').then(
            (m) => m.TeacherCirclesComponent,
          ),
      },
      {
        path: 'students/:id/education/:kind/new',
        title: 'إضافة سجل تعليمي | حلقات القرآن',
        loadComponent: () =>
          import('./features/education/education-editor.component').then(
            (m) => m.EducationEditorComponent,
          ),
      },
      {
        path: 'students/:id/education/:kind/:recordId',
        title: 'سجل تعليمي | حلقات القرآن',
        loadComponent: () =>
          import('./features/education/education-editor.component').then(
            (m) => m.EducationEditorComponent,
          ),
      },
      {
        path: 'students/:id/education/:kind',
        title: 'تعليم الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/education/education-list.component').then(
            (m) => m.EducationListComponent,
          ),
      },
      {
        path: 'students/:id/examinations/new',
        title: 'إضافة اختبار | حلقات القرآن',
        loadComponent: () =>
          import('./features/examinations/examination-editor.component').then(
            (m) => m.ExaminationEditorComponent,
          ),
      },
      {
        path: 'students/:id/examinations/:examId',
        title: 'اختبار الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/examinations/examination-editor.component').then(
            (m) => m.ExaminationEditorComponent,
          ),
      },
      {
        path: 'students/:id/examinations',
        title: 'اختبارات الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/examinations/examination-list.component').then(
            (m) => m.ExaminationListComponent,
          ),
      },
      {
        path: 'guardians',
        title: 'أولياء الأمور | حلقات القرآن',
        loadComponent: () =>
          import('./features/guardians/guardian-list.component').then(
            (m) => m.GuardianListComponent,
          ),
      },
      {
        path: 'guardians/new',
        title: 'إنشاء ولي أمر | حلقات القرآن',
        loadComponent: () =>
          import('./features/guardians/guardian-editor.component').then(
            (m) => m.GuardianEditorComponent,
          ),
      },
      {
        path: 'guardians/:id',
        title: 'ولي الأمر | حلقات القرآن',
        loadComponent: () =>
          import('./features/guardians/guardian-editor.component').then(
            (m) => m.GuardianEditorComponent,
          ),
      },
      {
        path: 'students/:id/guardian',
        title: 'ولي الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/guardians/student-guardian.component').then(
            (m) => m.StudentGuardianComponent,
          ),
      },
      {
        path: 'students',
        title: 'الطلاب | حلقات القرآن',
        loadComponent: () =>
          import('./features/students/student-list.component').then((m) => m.StudentListComponent),
      },
      {
        path: 'students/new',
        title: 'إنشاء طالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/students/student-editor.component').then(
            (m) => m.StudentEditorComponent,
          ),
      },
      {
        path: 'students/:id',
        title: 'بيانات الطالب | حلقات القرآن',
        loadComponent: () =>
          import('./features/students/student-editor.component').then(
            (m) => m.StudentEditorComponent,
          ),
      },
      {
        path: 'teachers',
        title: 'المعلمون | حلقات القرآن',
        loadComponent: () =>
          import('./features/teachers/teacher-list.component').then((m) => m.TeacherListComponent),
      },
      {
        path: 'teachers/new',
        title: 'إنشاء معلم | حلقات القرآن',
        loadComponent: () =>
          import('./features/teachers/teacher-editor.component').then(
            (m) => m.TeacherEditorComponent,
          ),
      },
      {
        path: 'teachers/link',
        title: 'ربط معلم | حلقات القرآن',
        loadComponent: () =>
          import('./features/teachers/teacher-link.component').then((m) => m.TeacherLinkComponent),
      },
      {
        path: 'teachers/:id',
        title: 'بيانات المعلم | حلقات القرآن',
        loadComponent: () =>
          import('./features/teachers/teacher-editor.component').then(
            (m) => m.TeacherEditorComponent,
          ),
      },
      {
        path: 'settings',
        title: 'القواميس والإعدادات | حلقات القرآن',
        loadComponent: () =>
          import('./features/settings/settings.component').then((m) => m.SettingsComponent),
      },
      {
        path: 'settings/education-levels',
        title: 'التحصيل الدراسي | حلقات القرآن',
        loadComponent: () =>
          import('./features/education-levels/education-levels.component').then(
            (m) => m.EducationLevelsComponent,
          ),
      },
      {
        path: 'settings/circle-levels',
        title: 'مستويات الحلقات | حلقات القرآن',
        loadComponent: () =>
          import('./features/circle-levels/circle-levels.component').then(
            (m) => m.CircleLevelsComponent,
          ),
      },
      {
        path: 'mosques/new',
        canMatch: [superAdministratorGuard],
        title: 'إنشاء جامع | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosques/mosque-editor/mosque-editor.component').then(
            (m) => m.MosqueEditorComponent,
          ),
      },
      {
        path: 'mosques/:id',
        title: 'بيانات الجامع | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosques/mosque-editor/mosque-editor.component').then(
            (m) => m.MosqueEditorComponent,
          ),
      },
      {
        path: 'mosque-admins',
        canMatch: [superAdministratorGuard],
        title: 'مديرو الجوامع | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosque-admins/mosque-admin-list.component').then(
            (m) => m.MosqueAdminListComponent,
          ),
      },
      {
        path: 'mosque-admins/new',
        canMatch: [superAdministratorGuard],
        title: 'إنشاء مدير | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosque-admins/mosque-admin-editor.component').then(
            (m) => m.MosqueAdminEditorComponent,
          ),
      },
      {
        path: 'mosque-admins/:id',
        canMatch: [superAdministratorGuard],
        title: 'بيانات المدير | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosque-admins/mosque-admin-editor.component').then(
            (m) => m.MosqueAdminEditorComponent,
          ),
      },
      {
        path: 'mosques',
        title: 'الجوامع المتاحة | حلقات القرآن',
        loadComponent: () =>
          import('./features/mosques/mosque-list/mosque-list.component').then(
            (m) => m.MosqueListComponent,
          ),
      },
      {
        path: 'preview',
        title: 'معاينة الواجهة | حلقات القرآن',
        loadComponent: () =>
          import('./features/preview/preview.component').then((m) => m.PreviewComponent),
      },
      {
        path: '**',
        title: 'الصفحة غير موجودة | حلقات القرآن',
        loadComponent: () =>
          import('./shared/not-found/not-found.component').then((m) => m.NotFoundComponent),
      },
    ],
  },
];
