import { Component, inject } from '@angular/core';
import { AppearanceService } from '../core/config/appearance.service';

@Component({
  selector: 'app-theme-toggle',
  template: `
    <button
      type="button"
      [attr.aria-label]="appearance.dark() ? 'تفعيل الوضع الفاتح' : 'تفعيل الوضع الداكن'"
      (click)="appearance.toggle()"
    >
      <span class="theme-label">الوضع </span>{{ appearance.dark() ? 'الفاتح' : 'الداكن' }}
    </button>
  `,
  styles: `
    :host {
      display: inline-flex;
      flex-shrink: 0;
    }
    button {
      min-block-size: 2.75rem;
      padding: 0.42rem 0.72rem;
      border: 1px solid var(--app-border-strong);
      border-radius: 0.45rem;
      color: var(--app-primary);
      background: var(--app-surface-subtle);
      font-size: 0.92rem;
      font-weight: 600;
      white-space: nowrap;
      cursor: pointer;
    }
    button:hover {
      background: var(--app-primary-soft);
    }
    @media (max-width: 480px) {
      .theme-label {
        display: none;
      }
    }
  `,
})
export class ThemeToggleComponent {
  protected readonly appearance = inject(AppearanceService);
}
