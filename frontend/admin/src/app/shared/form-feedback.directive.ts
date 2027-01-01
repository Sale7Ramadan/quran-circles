import { Directive, ElementRef, OnDestroy, effect, inject, input } from '@angular/core';
import { ApiFailure } from '../core/http/api-error';

@Directive({
  selector: '[appFormFeedback]',
  host: { '(submit)': 'focusInvalid()' },
})
export class FormFeedbackDirective implements OnDestroy {
  readonly failure = input<ApiFailure | null>(null, { alias: 'appFormFeedback' });
  private readonly form = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly browser = this.form.ownerDocument.defaultView;
  private frame = 0;

  constructor() {
    effect(() => {
      const failure = this.failure();
      if (failure && Object.keys(failure.fieldErrors).length) this.focusInvalid();
    });
  }

  fieldMessage(field: string): string | undefined {
    const fields = this.failure()?.fieldErrors;
    const key = Object.keys(fields ?? {}).find(
      (value) => value.toLowerCase() === field.toLowerCase(),
    );
    return key ? fields?.[key]?.[0] : undefined;
  }

  focusInvalid(): void {
    this.browser?.cancelAnimationFrame(this.frame);
    this.frame =
      this.browser?.requestAnimationFrame(() => {
        for (const error of this.form.querySelectorAll<HTMLElement>('[data-invalid-field]')) {
          if (!error.getClientRects().length) continue;
          const target = this.form.ownerDocument.getElementById(
            error.dataset['invalidField'] ?? '',
          );
          if (!target || !this.form.contains(target)) continue;
          const field = target.matches('input, select, textarea, button')
            ? target
            : target.querySelector<HTMLElement>(
                'input:not(:disabled), select:not(:disabled), button:not(:disabled)',
              );
          if (!field || field.matches(':disabled')) continue;
          field.focus();
          return;
        }
      }) ?? 0;
  }

  ngOnDestroy(): void {
    this.browser?.cancelAnimationFrame(this.frame);
  }
}
