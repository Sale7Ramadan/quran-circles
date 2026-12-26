import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-forbidden',
  imports: [ButtonModule, RouterLink],
  template: `
    <main class="status-page">
      <span class="status-code">وصول مقيّد</span>
      <h1>هذه الصفحة غير متاحة لحسابك</h1>
      <p>الوصول مرتبط بدور حسابك وصلاحياته. لوحة الإدارة مخصصة لمدير النظام ومدير الجامع.</p>
      @if (auth.isAdministrator()) {
        <p-button label="العودة إلى مساحة العمل" routerLink="/mosques" severity="secondary" />
      }
      @if (auth.user()) {
        <p-button label="تسجيل الخروج" [disabled]="auth.busy()" (onClick)="auth.logout()" />
      } @else {
        <p-button label="تسجيل الدخول" routerLink="/login" />
      }
    </main>
  `,
})
export class ForbiddenComponent {
  protected readonly auth = inject(AuthService);
}
