import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./layout/admin-layout/admin-layout.component').then((m) => m.AdminLayoutComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'preview' },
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
