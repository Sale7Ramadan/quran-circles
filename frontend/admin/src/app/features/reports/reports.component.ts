import { Component, computed, inject, linkedSignal, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { IconComponent } from '../../shared/icon.component';
import { mosqueScope, ScopedRead, PageChange, validPage } from '../../shared/scoped-read';
import { damascusToday } from '../attendance/attendance-form';
import { ReportsApiService } from './reports.api';
import {
  details,
  Dimension,
  dimensions,
  Filters,
  initial,
  invalidPeriod,
  ReportKind,
  ReportState,
  titles,
} from './reports.models';

@Component({
  selector: 'app-reports',
  imports: [
    RouterLink,
    FormsModule,
    ButtonModule,
    PageControlsComponent,
    RequestFeedbackComponent,
    IconComponent,
  ],
  templateUrl: './reports.component.html',
  styleUrl: './reports.component.scss',
})
export class ReportsComponent {
  readonly context = inject(MosqueContextService);
  private readonly api = inject(ReportsApiService);
  private readonly destroy = inject(DestroyRef);
  readonly owner = mosqueScope();
  readonly kinds = Object.keys(titles) as ReportKind[];
  readonly titles = titles;
  readonly today = damascusToday;
  readonly dimensions = dimensions;
  readonly keys = Object.keys(dimensions) as Dimension[];
  readonly state = linkedSignal(() => {
    this.owner();
    return initial();
  });
  readonly draft = linkedSignal(() => ({ ...this.state().filters }));
  readonly trail = linkedSignal(() => {
    this.owner();
    return [] as ReportState[];
  });
  readonly invalid = computed(() => invalidPeriod(this.draft()));
  readonly dirty = computed(() =>
    Object.entries(this.draft()).some(([k, v]) => this.state().filters[k as keyof Filters] !== v),
  );
  readonly options = new ScopedRead(this.owner, () =>
    this.api.options(this.context.selected()!.id),
  );
  readonly choices = computed(() => {
    const v = this.options.value();
    return {
      circleId: v?.circles ?? [],
      teacherId: v?.teachers ?? [],
      studentId: v?.students ?? [],
      levelId: v?.levels ?? [],
    };
  });
  private readonly readKey = computed(() =>
    this.owner() ? this.owner() + JSON.stringify(this.state()) : null,
  );
  readonly read = new ScopedRead(this.readKey, () =>
    this.api.read(this.context.selected()!.id, this.state()),
  );
  readonly downloading = linkedSignal(() => {
    this.readKey();
    return '';
  });
  readonly message = linkedSignal(() => {
    this.readKey();
    return '';
  });
  readonly selectedFilters = computed(() =>
    this.keys
      .map((k) => this.choices()[k].find((x) => x.id === this.state().filters[k])?.name)
      .filter(Boolean),
  );
  change(key: keyof Filters, value: string) {
    this.draft.update((filters) => ({ ...filters, [key]: value }));
  }
  apply() {
    if (this.invalid() || this.downloading()) return;
    this.trail.set([]);
    this.state.update((s) => ({ ...s, history: false, page: 1, filters: { ...this.draft() } }));
  }
  reset() {
    this.trail.set([]);
    this.state.set({ ...initial(), kind: this.state().kind });
  }
  tab(kind: ReportKind) {
    this.trail.set([]);
    this.state.update((s) => ({ ...s, kind, page: 1, history: false }));
  }
  open(id: string) {
    if (this.state().history || this.dirty()) return;
    this.trail.update((t) => [...t, this.state()]);
    this.state.set(details(this.state(), id));
  }
  back() {
    const previous = this.trail().at(-1);
    if (previous) {
      this.state.set(previous);
      this.trail.update((t) => t.slice(0, -1));
    }
  }
  turn(page: PageChange) {
    if (validPage(page)) this.state.update((s) => ({ ...s, ...page }));
  }
  percent(label: string, value: string | number | null) {
    return label.endsWith('%') && typeof value === 'number';
  }
  exportFile(format: 'pdf' | 'xlsx') {
    const mosque = this.context.selected(),
      owner = this.readKey(),
      current = this.state();
    if (!owner || !mosque || !this.read.value() || this.downloading() || this.dirty()) return;
    this.message.set('');
    this.downloading.set(format);
    this.api
      .download(mosque.id, current, format)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (blob) => {
          if (this.readKey() !== owner) return;
          this.downloading.set('');
          const link = document.createElement('a');
          link.href = URL.createObjectURL(blob);
          link.download =
            current.kind + '-' + current.filters.from + '-' + current.filters.to + '.' + format;
          link.click();
          setTimeout(() => URL.revokeObjectURL(link.href), 1000);
        },
        error: (err) => {
          if (this.readKey() !== owner) return;
          this.downloading.set('');
          this.message.set(
            err.status === 409
              ? 'تجاوز التقرير ٢٠٠٠ صف. ضيّق الفترة أو الفلاتر.'
              : 'تعذّر تصدير التقرير. تحقق من الاتصال والصلاحيات وحاول مجدداً.',
          );
        },
      });
  }
}
