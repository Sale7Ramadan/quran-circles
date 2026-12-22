import { InputTextModule } from 'primeng/inputtext';
import { Component, inject, linkedSignal, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import {
  PageChange,
  ScopedRead,
  bindSearch,
  mosqueScope,
  validPage,
} from '../../shared/scoped-read';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  currentPick,
} from '../../shared/paged-picker.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { CircleLevelsApiService } from '../circle-levels/circle-levels.api';
import { TeachersApiService } from '../teachers/teachers.api';
import { CirclesApiService } from './circles.api';
import { CircleQuery } from './circles.models';
@Component({
  selector: 'app-circle-list',
  imports: [
    InputTextModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PageControlsComponent,
    RequestFeedbackComponent,
    PagedPickerComponent,
  ],
  templateUrl: './circle-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class CircleListComponent {
  readonly currentPick = currentPick;
  readonly context = inject(MosqueContextService);
  private readonly api = inject(CirclesApiService);
  private readonly levelsApi = inject(CircleLevelsApiService);
  private readonly teachers = inject(TeachersApiService);
  readonly owner = mosqueScope();
  readonly teacher = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  private defaults(): CircleQuery {
    return {
      page: 1,
      pageSize: 30,
      search: '',
      isActive: null,
      gender: null,
      levelId: null,
      teacherId: null,
      sortBy: 'createdAt',
      sortDirection: 'desc',
    };
  }
  readonly query = signal(this.defaults());
  readonly search = new FormControl('', { nonNullable: true });
  readonly read = new ScopedRead(
    this.owner,
    () => this.api.list(this.context.selected()!.id, this.query()),
    () => {},
    () => this.query.set(this.defaults()),
  );
  readonly levels = new ScopedRead(this.owner, () =>
    this.levelsApi.list(this.context.selected()!.id, null),
  );
  readonly teacherSource: PickerLoader = (search, page, pageSize) =>
    this.teachers
      .list(this.context.selected()!.id, {
        page,
        pageSize,
        search,
        isActive: null,
        gender: null,
        sortBy: 'fullName',
        sortDirection: 'asc',
      })
      .pipe(map((p) => ({ ...p, items: p.items.map((t) => ({ id: t.id, label: t.fullName })) })));
  constructor() {
    bindSearch(
      this.search,
      this.owner,
      this.read.blocked,
      () => this.query().search,
      (search) => {
        if (search.length <= 150) this.filter({ search });
      },
    );
  }
  filter(patch: Partial<CircleQuery>) {
    if (this.read.blocked() || !this.owner()) return;
    this.query.update((q) => ({ ...q, ...patch, page: 1 }));
    this.read.reload();
  }
  selectTeacher(value: PickerOption | null) {
    this.teacher.set(value);
    this.filter({ teacherId: value?.id ?? null });
  }
  select(event: Event, field: 'isActive' | 'gender' | 'levelId' | 'sortBy') {
    const value = (event.target as HTMLSelectElement).value;
    if (field === 'isActive') this.filter({ isActive: value === '' ? null : value === 'true' });
    else if (field === 'gender')
      this.filter({ gender: value === '1' ? 1 : value === '2' ? 2 : null });
    else if (field === 'levelId') this.filter({ levelId: value || null });
    else
      this.filter({
        sortBy: value === 'name' ? 'name' : 'createdAt',
        sortDirection: value === 'name' ? 'asc' : 'desc',
      });
  }
  page(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query.update((q) => ({ ...q, ...value }));
      this.read.reload();
    }
  }
}
