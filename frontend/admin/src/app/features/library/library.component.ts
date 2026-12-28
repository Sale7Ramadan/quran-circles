import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Observable, forkJoin, map, switchMap } from 'rxjs';
import { InputTextModule } from 'primeng/inputtext';
import { ApiFailure, apiFailure } from '../../core/http/api-error';
import { Page, PageChange, validPage } from '../../shared/scoped-read';
import { IconComponent } from '../../shared/icon.component';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { LibraryApiService } from './library-api.service';
import { LibraryEditorComponent } from './library-editor.component';
import {
  Category,
  Editor,
  EditorValues,
  Lesson,
  movedIds,
  PublicationFilter,
  Section,
} from './library.models';

@Component({
  selector: 'app-library',
  imports: [
    ReactiveFormsModule,
    InputTextModule,
    IconComponent,
    ConfirmActionComponent,
    RequestFeedbackComponent,
    PageControlsComponent,
    LibraryEditorComponent,
  ],
  templateUrl: './library.component.html',
  styleUrl: './library.component.scss',
})
export class LibraryComponent {
  private readonly api = inject(LibraryApiService);
  private readonly destroy = inject(DestroyRef);
  readonly busy = signal(false);
  readonly notice = signal('');
  readonly failure = signal<ApiFailure | null>(null);
  readonly categories = signal<Category[]>([]);
  readonly categoryId = signal('');
  readonly category = computed(() => this.categories().find((c) => c.id === this.categoryId()));
  readonly names = computed(() => new Map(this.categories().map((c) => [c.id, c])));
  readonly page = signal<Page<Lesson> | null>(null);
  readonly lesson = signal<Lesson | null>(null);
  readonly sections = signal<Section[]>([]);
  readonly preview = signal(false);
  readonly editor = signal<Editor | null>(null);
  readonly confirmation = signal<{ message: string; action: () => void } | null>(null);
  readonly search = new FormControl('', { nonNullable: true });
  readonly filter = new FormControl<PublicationFilter>('all', { nonNullable: true });
  readonly filters = new FormGroup({ search: this.search, filter: this.filter });
  private paging: PageChange = { page: 1, pageSize: 30 };
  private openedId = '';
  private term = '';
  private state: PublicationFilter = 'all';

  constructor() {
    this.reload();
  }
  private request<T>(source: Observable<T>, success: (data: T) => void, writing = false) {
    if (this.busy()) return;
    this.busy.set(true);
    if (writing) this.notice.set('');
    this.failure.set(null);
    source.pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: (value) => {
        this.busy.set(false);
        success(value);
      },
      error: (err) => {
        this.busy.set(false);
        const f = apiFailure(err);
        if (writing && (f.status === 0 || f.status >= 500)) {
          f.message = 'تعذّر التأكد من الحفظ. حدّث البيانات قبل إعادة المحاولة.';
        }
        if (
          writing &&
          (f.status === 409 || f.status === 404 || f.status === 0 || f.status >= 500)
        ) {
          this.editor.set(null);
          this.lesson.set(null);
          this.sections.set([]);
          this.page.set(null);
        }
        this.failure.set(f);
      },
    });
  }

  reload(message = '') {
    if (this.busy()) return;
    this.notice.set(message);
    this.lesson.set(null);
    this.sections.set([]);
    this.page.set(null);
    if (this.openedId) {
      // Fetch the parent version before its sections so a concurrent edit invalidates publishing.
      this.request(
        forkJoin({
          categories: this.api.categories(),
          detail: this.api
            .lesson(this.openedId)
            .pipe(
              switchMap((lesson) =>
                this.api.sections(lesson.id).pipe(map((sections) => ({ lesson, sections }))),
              ),
            ),
        }),
        ({ categories, detail }) => {
          this.categories.set(categories);
          this.lesson.set(detail.lesson);
          this.sections.set(detail.sections);
        },
      );
      return;
    }
    this.request(
      forkJoin({
        categories: this.api.categories(),
        page: this.api.contents(this.categoryId(), this.term, this.state, this.paging),
      }),
      ({ categories, page }) => {
        this.categories.set(categories);
        if (this.categoryId() && !this.category()) {
          this.choose('');
          this.notice.set(message);
          return;
        }
        if (!page.items.length && page.page > 1) {
          this.paging.page = Math.max(1, page.totalPages);
          this.reload(message);
          return;
        }
        this.page.set(page);
      },
    );
  }

  choose(id: string) {
    if (this.busy()) return;
    this.categoryId.set(id);
    this.search.reset();
    this.filter.reset();
    this.apply();
  }
  apply() {
    if (this.busy()) return;
    this.term = this.search.value.trim();
    this.state = this.filter.value;
    this.turn({ page: 1, pageSize: this.paging.pageSize });
  }
  turn(change: PageChange) {
    if (!this.busy() && validPage(change)) {
      this.paging = { ...change };
      this.reload();
    }
  }
  open(id: string, message = '') {
    if (this.busy()) return;
    this.openedId = id;
    this.preview.set(false);
    this.reload(message);
  }
  edit(editor: Editor | null) {
    if (this.busy()) return;
    this.failure.set(null);
    this.notice.set('');
    this.editor.set(editor);
  }
  save({ title, text, displayOrder, categoryId }: EditorValues) {
    const e = this.editor();
    if (!e || this.busy()) return;
    if (e.kind === 'category') {
      this.request(
        this.api.saveCategory(e.item, { name: title, description: text, displayOrder }),
        (category) => {
          this.editor.set(null);
          this.choose(category.id);
          this.notice.set('تم حفظ التصنيف.');
        },
        true,
      );
    } else if (e.kind === 'lesson') {
      this.request(
        this.api.saveLesson(e.item, { categoryId, title, description: text, displayOrder }),
        (item) => {
          this.editor.set(null);
          this.categoryId.set(item.categoryId);
          this.open(
            item.id,
            e.item ? 'تم تعديل الدرس.' : 'حُفظت المسودة. أضف أقسام الدرس ثم عاينه قبل النشر.',
          );
        },
        true,
      );
    } else {
      this.request(
        this.api.saveSection(e.parent, e.item, { title, body: text, displayOrder }),
        () => {
          this.editor.set(null);
          this.reload('تم حفظ القسم.');
        },
        true,
      );
    }
  }
  private confirm(message: string, operation: Observable<unknown>, success: string, back = false) {
    if (this.busy()) return;
    this.confirmation.set({
      message,
      action: () => {
        this.confirmation.set(null);
        this.request(operation, () => (back ? this.open('', success) : this.reload(success)), true);
      },
    });
  }
  activate(c: Category) {
    this.confirm(
      c.isActive
        ? 'إيقاف التصنيف يخفي كل دروسه عن الزوار. تبقى حالة نشر كل درس محفوظة.'
        : 'تفعيل التصنيف يعيد إظهار دروسه المنشورة للزوار.',
      this.api.activate(c),
      'تم تحديث حالة التصنيف.',
    );
  }
  removeCategory(c: Category) {
    if (this.categoryId() === c.id && this.page()?.totalCount) {
      this.notice.set('');
      this.failure.set({
        status: 409,
        message: 'لا يمكن حذف تصنيف فيه دروس. انقل دروسه أو احذفها أولاً.',
        fieldErrors: {},
        retryAt: null,
      });
      return;
    }
    this.confirm(
      'حذف تصنيف «' + c.name + '»؟ يمكن حذف التصنيفات الفارغة فقط.',
      this.api.remove('categories', c),
      'حُذف التصنيف.',
    );
  }
  publish(l: Lesson) {
    const active = this.names().get(l.categoryId)?.isActive;
    this.confirm(
      l.isPublished
        ? 'إلغاء نشر الدرس وإخفاء جميع أقسامه عن الزوار؟'
        : active
          ? 'نشر الدرس بكل أقسامه للزوار؟'
          : 'التصنيف موقوف. سيظهر الدرس للزوار عند تفعيله. متابعة النشر؟',
      this.api.publish(l),
      l.isPublished ? 'أُلغي النشر.' : 'تم نشر الدرس.',
    );
  }
  removeLesson(l: Lesson) {
    this.confirm(
      'حذف درس «' + l.title + '» وجميع أقسامه نهائياً؟',
      this.api.remove('contents', l),
      'حُذف الدرس وأقسامه.',
      true,
    );
  }
  removeSection(s: Section) {
    this.confirm(
      'حذف قسم «' + s.title + '» من الدرس؟',
      this.api.remove('sections', s),
      'حُذف القسم.',
    );
  }
  move(index: number, delta: -1 | 1) {
    const parent = this.lesson(),
      ids = movedIds(this.sections(), index, delta);
    if (!parent || !ids || this.busy()) return;
    this.request(this.api.reorder(parent, ids), () => this.reload('تم تحديث ترتيب الأقسام.'), true);
  }
}
