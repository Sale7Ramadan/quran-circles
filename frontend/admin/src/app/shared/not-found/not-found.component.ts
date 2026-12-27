import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink, ButtonModule],
  template: `<section class="status-page">
    <span class="status-code" aria-hidden="true">404 / صفحة غير موجودة</span>
    <h1>هذا الرابط لا يقود إلى صفحة</h1>
    <p>قد يكون العنوان غير صحيح أو تغيّر مسار الصفحة. ارجع إلى مساحة العمل للمتابعة.</p>
    <p-button routerLink="/mosques" label="العودة إلى مساحة العمل" />
  </section>`,
})
export class NotFoundComponent {}
