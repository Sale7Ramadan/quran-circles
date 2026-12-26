import { Component, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { PageChange, validPage } from './scoped-read';
@Component({
  selector: 'app-page-controls',
  imports: [ButtonModule],
  template: ` @if (page(); as p) {
    <div class="pager">
      <p-button
        label="السابق"
        severity="secondary"
        [disabled]="disabled() || !p.hasPreviousPage"
        (onClick)="send(p.page - 1, p.pageSize)"
      />
      <span class="page-count"
        >الصفحة {{ p.page }} من {{ p.totalPages || 1 }} — {{ p.totalCount }} نتيجة</span
      >
      <p-button
        label="التالي"
        severity="secondary"
        [disabled]="disabled() || !p.hasNextPage"
        (onClick)="send(p.page + 1, p.pageSize)"
      />
      <label
        >حجم الصفحة
        <select
          aria-label="حجم الصفحة"
          [value]="p.pageSize"
          [disabled]="disabled()"
          (change)="size($event)"
        >
          <option value="30">30</option>
          <option value="50">50</option>
          <option value="100">100</option>
        </select></label
      >
    </div>
  }`,
  styleUrl: './admin-pages.scss',
})
export class PageControlsComponent {
  readonly page = input<{
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
    hasPreviousPage: boolean;
    hasNextPage: boolean;
  } | null>(null);
  readonly disabled = input(false);
  readonly changed = output<PageChange>();
  send(page: number, pageSize: number) {
    if (!this.disabled() && validPage({ page, pageSize })) this.changed.emit({ page, pageSize });
  }
  size(event: Event) {
    this.send(1, Number((event.target as HTMLSelectElement).value));
  }
}
