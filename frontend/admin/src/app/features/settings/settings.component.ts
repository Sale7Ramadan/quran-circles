import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MosqueContextService } from '../../core/mosque-context.service';
@Component({
  selector: 'app-settings',
  imports: [RouterLink],
  styleUrl: '../../shared/admin-pages.scss',
  template: ` <div class="heading">
      <div>
        <h1>القواميس والإعدادات</h1>
        <p>القيم المعتمدة لبيانات الطلاب ومستويات الحلقات، وبيانات الجامع.</p>
      </div>
    </div>
    <div class="form-grid">
      <section class="panel">
        <h2>التحصيل الدراسي</h2>
        <p class="hint">قاموس موحد لجميع الجوامع. التعديل لمدير النظام.</p>
        <a routerLink="/settings/education-levels">عرض التحصيل الدراسي</a>
      </section>
      <section class="panel">
        <h2>مستويات الحلقات</h2>
        @if (context.selected(); as mosque) {
          <p>{{ mosque.name }}</p>
          <p class="hint">مستويات هذا الجامع وترتيب عرضها وحالتها.</p>
          <a routerLink="/settings/circle-levels">إدارة مستويات الحلقات</a>
        } @else {
          <p class="hint">اختر جامعاً لعرض مستوياته.</p>
          <a routerLink="/mosques">اختيار الجامع</a>
        }
      </section>
      <section class="panel">
        <h2>بيانات الجامع</h2>
        @if (context.selected(); as mosque) {
          <p>{{ mosque.name }}</p>
          <a [routerLink]="['/mosques', mosque.id]">عرض وتعديل بيانات الجامع</a>
        } @else {
          <p class="hint">اختر جامعاً للوصول إلى بياناته.</p>
          <a routerLink="/mosques">اختيار الجامع</a>
        }
      </section>
    </div>`,
})
export class SettingsComponent {
  protected readonly context = inject(MosqueContextService);
}
