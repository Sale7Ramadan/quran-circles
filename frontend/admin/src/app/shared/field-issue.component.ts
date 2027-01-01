import { Component, inject, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { FormFeedbackDirective } from './form-feedback.directive';

@Component({
  selector: 'app-field-issue',
  template: `
    @if (message(); as text) {
      <span class="field-error" [id]="target() + '-error'" [attr.data-invalid-field]="target()">
        {{ text }}
      </span>
    }
  `,
})
export class FieldIssueComponent {
  readonly control = input<AbstractControl | null>(null);
  readonly target = input.required<string>();
  readonly name = input('');
  readonly hint = input.required<string>();
  readonly extra = input('');
  private readonly feedback = inject(FormFeedbackDirective, { optional: true });

  protected message(): string {
    const problem = this.name() ? this.feedback?.fieldMessage(this.name()) : undefined;
    const control = this.control();
    if (problem) return problem;
    if (!control?.touched || !control.invalid) return this.extra();
    if (control.hasError('passwordLength')) return 'طول كلمة المرور لازم يكون بين 8 و128 محرفاً.';
    if (control.hasError('passwordComposition')) return 'أضف حرفاً ورقماً على الأقل.';
    if (control.hasError('required') && ['password', 'newPassword'].includes(this.name())) {
      return 'أدخل كلمة المرور.';
    }
    return this.hint();
  }
}
