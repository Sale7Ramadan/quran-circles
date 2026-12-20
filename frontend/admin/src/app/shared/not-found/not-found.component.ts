import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink, ButtonModule],
  template: `
    <section class="tw:space-y-4">
      <h1>الصفحة غير موجودة</h1>
      <p class="app-readonly-note">تأكد من العنوان، أو ارجع إلى معاينة الواجهة.</p>
      <p-button routerLink="/preview" label="العودة إلى المعاينة" />
    </section>
  `,
})
export class NotFoundComponent {}
