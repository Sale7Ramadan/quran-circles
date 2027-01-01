import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, input, linkedSignal, output } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { Page, PageChange, ScopedRead, bindSearch, mosqueScope, validPage } from './scoped-read';
import { PageControlsComponent } from './page-controls.component';
import { RequestFeedbackComponent } from './request-feedback.component';
export interface PickerOption {
  id: string;
  label: string;
}
export interface PickerSelection extends PickerOption {
  scope: string;
}
export function currentPick(value: PickerSelection, scope: string | null) {
  return !!scope && value.scope === scope;
}
export type PickerLoader = (
  search: string,
  page: number,
  pageSize: number,
) => Observable<Page<PickerOption>>;
@Component({
  selector: 'app-paged-picker',
  imports: [
    InputTextModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    PageControlsComponent,
    RequestFeedbackComponent,
  ],
  template: ` <div class="picker-field" [class.picker-trigger-only]="triggerLabel() && !value()">
      @if (!triggerLabel() || value()) {
        <span>{{ label() }}: {{ value()?.label || 'لم يتم الاختيار' }}</span>
      }
      <p-button
        [label]="triggerLabel() || 'اختيار ' + label()"
        [severity]="primary() ? 'primary' : 'secondary'"
        [outlined]="!primary()"
        [disabled]="disabled() || !scope()"
        (onClick)="open.set(true)"
      />
    </div>
    @if (open()) {
      <p-dialog
        [header]="'اختيار ' + label()"
        [visible]="true"
        [modal]="true"
        [rtl]="true"
        [draggable]="false"
        [style]="{ width: 'min(44rem, calc(100vw - 2rem))' }"
        closeAriaLabel="إغلاق الاختيار"
        (visibleChange)="!$event && open.set(false)"
      >
        @if (searchable()) {
          <label
            >{{ searchLabel() }}
            <input
              pInputText
              [attr.aria-label]="searchLabel()"
              [formControl]="search"
              maxlength="150"
              [readOnly]="read.blocked() || disabled()"
          /></label>
        }
        <app-request-feedback [failure]="read.failure()" />
        <p-button
          label="تحديث النتائج"
          severity="secondary"
          [disabled]="read.loading() || read.blocked() || disabled()"
          (onClick)="read.reload()"
        />
        @if (read.loading()) {
          <p role="status">جارٍ البحث…</p>
        }
        @if (read.value(); as page) {
          @if (!page.items.length) {
            <p class="empty-state">لا توجد نتائج مطابقة.</p>
          }
          <ul class="picker-results">
            @for (option of page.items; track option.id) {
              <li>
                {{ option.label }}
                <p-button
                  label="اختيار"
                  [ariaLabel]="'اختيار ' + option.label"
                  [disabled]="disabled() || read.blocked()"
                  (onClick)="choose(option)"
                />
              </li>
            }
          </ul>
          <app-page-controls
            [page]="page"
            [disabled]="read.blocked() || disabled()"
            (changed)="changePage($event)"
          />
        }
      </p-dialog>
    }`,
  styleUrl: './admin-pages.scss',
})
export class PagedPickerComponent {
  readonly scope = input<string | null>(null);
  readonly label = input('السجل');
  readonly primary = input(false);
  readonly triggerLabel = input('');
  readonly value = input<PickerOption | null>(null);
  readonly disabled = input(false);
  readonly load = input.required<PickerLoader>();
  readonly selected = output<PickerSelection>();
  readonly searchable = input(true);
  readonly searchLabel = input('البحث بالاسم');
  readonly open = linkedSignal(() => {
    this.scope();
    return false;
  });
  private readonly liveScope = mosqueScope();
  private readonly owner = computed(() => {
    const live = this.liveScope(),
      scope = this.scope();
    return this.open() && !this.disabled() && live && scope?.startsWith(live) ? scope : null;
  });
  readonly search = new FormControl('', { nonNullable: true });
  private query = { search: '', page: 1, pageSize: 30 };
  readonly read = new ScopedRead(
    this.owner,
    () => this.load()(this.query.search, this.query.page, this.query.pageSize),
    () => {},
    () => {
      this.query = { search: '', page: 1, pageSize: 30 };
    },
  );
  constructor() {
    bindSearch(
      this.search,
      this.owner,
      this.read.blocked,
      () => this.query.search,
      (value) => {
        if (value.length <= 150) {
          this.query = { ...this.query, search: value, page: 1 };
          this.read.reload();
        }
      },
    );
  }
  changePage(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query = { ...this.query, ...value };
      this.read.reload();
    }
  }
  choose(value: PickerOption) {
    if (
      this.owner() &&
      !this.disabled() &&
      !this.read.blocked() &&
      this.read.value()?.items.some((row) => row.id === value.id)
    ) {
      this.selected.emit({ ...value, scope: this.scope()! });
      this.open.set(false);
    }
  }
}
