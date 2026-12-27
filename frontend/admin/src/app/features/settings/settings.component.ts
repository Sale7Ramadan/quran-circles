import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MosqueContextService } from '../../core/mosque-context.service';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'app-settings',
  imports: [RouterLink, IconComponent],
  styleUrl: '../../shared/admin-pages.scss',
  template: `
    <div class="heading">
      <div>
        <p class="eyebrow">إدارة مساحة العمل</p>
        <h1>القواميس والإعدادات</h1>
        <p>مراجع منظمة للبيانات، وإعدادات خاصة بالجامع.</p>
      </div>
    </div>
    <section class="settings-section" aria-labelledby="mosque-settings-title">
      <div class="settings-intro">
        <span class="section-label">01 / مساحة العمل</span>
        <h2 id="mosque-settings-title">إعدادات الجامع</h2>
        <p>البيانات الأساسية والمستويات الخاصة بالجامع المختار.</p>
      </div>
      <div class="settings-items">
        @if (context.selected(); as mosque) {
          <a class="settings-item" [routerLink]="['/mosques', mosque.id]"
            ><span class="settings-icon"><app-icon name="mosque" /></span
            ><span
              ><strong>بيانات الجامع</strong
              ><small>{{ mosque.name }} — عرض البيانات وتعديلها.</small></span
            ><app-icon name="arrow"
          /></a>
          <a class="settings-item" routerLink="/settings/circle-levels"
            ><span class="settings-icon"><app-icon name="circles" /></span
            ><span
              ><strong>مستويات الحلقات</strong
              ><small>المستويات وترتيب عرضها وحالتها داخل الجامع.</small></span
            ><app-icon name="arrow"
          /></a>
        } @else {
          <div class="empty-state">
            <strong>اختر مساحة عمل أولاً</strong>
            <p>اختر جامعاً للوصول إلى بياناته ومستويات حلقاته.</p>
            <a routerLink="/mosques">اختيار الجامع</a>
          </div>
        }
      </div>
    </section>
    <section class="settings-section" aria-labelledby="dictionary-settings-title">
      <div class="settings-intro">
        <span class="section-label">02 / القواميس</span>
        <h2 id="dictionary-settings-title">مراجع البيانات</h2>
        <p>قيم موحّدة تسهّل إدخال البيانات وقراءتها.</p>
      </div>
      <div class="settings-items">
        <a class="settings-item" routerLink="/settings/education-levels"
          ><span class="settings-icon"><app-icon name="book" /></span
          ><span
            ><strong>التحصيل الدراسي</strong
            ><small>قاموس مشترك لجميع الجوامع. التعديل لمدير النظام.</small></span
          ><app-icon name="arrow"
        /></a>
      </div>
    </section>
  `,
})
export class SettingsComponent {
  protected readonly context = inject(MosqueContextService);
}
