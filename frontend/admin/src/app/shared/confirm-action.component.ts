import { Component, input, output } from '@angular/core';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
@Component({
  selector: 'app-confirm-action',
  imports: [DialogModule, ButtonModule],
  template: ` @if (open()) {
    <p-dialog
      header="تأكيد العملية"
      [visible]="true"
      [modal]="true"
      [rtl]="true"
      [draggable]="false"
      [resizable]="false"
      [closable]="!disabled()"
      closeAriaLabel="إلغاء"
      [style]="{ width: 'min(32rem, calc(100vw - 2rem))' }"
      (visibleChange)="!$event && cancel()"
    >
      <p>{{ message() }}</p>
      <div class="actions">
        <p-button
          label="تأكيد العملية"
          severity="danger"
          [disabled]="disabled()"
          (onClick)="!disabled() && confirmed.emit()"
        /><p-button
          label="إلغاء"
          severity="secondary"
          [outlined]="true"
          [disabled]="disabled()"
          (onClick)="cancel()"
        />
      </div>
    </p-dialog>
  }`,
  styleUrl: './admin-pages.scss',
})
export class ConfirmActionComponent {
  readonly open = input(false);
  readonly message = input('');
  readonly disabled = input(false);
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
  cancel() {
    if (!this.disabled()) this.cancelled.emit();
  }
}
