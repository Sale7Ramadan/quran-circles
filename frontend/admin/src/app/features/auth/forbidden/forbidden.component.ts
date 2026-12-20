import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-forbidden',
  imports: [ButtonModule, RouterLink],
  template: `
    <main class="forbidden">
      <h1>لوحة الإدارة غير متاحة لهذا الحساب</h1>
      <p>هذه الواجهة لمدير النظام ومدير الجامع.</p>
      @if (auth.user()) {
        <p-button label="تسجيل الخروج" [disabled]="auth.busy()" (onClick)="auth.logout()" />
      } @else {
        <p-button label="تسجيل الدخول" routerLink="/login" />
      }
    </main>
  `,
  styles: `
    .forbidden {
      max-inline-size: 42rem;
      margin: 4rem auto;
      padding: 1.5rem;
    }
    p {
      margin-block: 1rem 2rem;
      color: var(--app-muted);
    }
  `,
})
export class ForbiddenComponent {
  protected readonly auth = inject(AuthService);
}
