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
      { path: '', pathMatch: 'full', redirectTo: 'mosques' },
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
