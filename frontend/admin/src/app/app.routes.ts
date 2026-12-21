import { Routes } from '@angular/router';
import { administratorGuard, loginGuard } from './core/auth/auth.guards';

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
