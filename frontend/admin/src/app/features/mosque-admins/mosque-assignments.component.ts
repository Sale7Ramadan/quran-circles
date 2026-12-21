import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { MosqueAdminDirectoryService } from './mosque-admin-directory.service';
import { MosqueAdminsApiService } from './mosque-admins.api';
import { AdminAssignmentPage } from './mosque-admins.models';
@Component({
  selector: 'app-mosque-assignments',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  providers: [MosqueAdminDirectoryService],
  templateUrl: './mosque-assignments.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class MosqueAssignmentsComponent {
  readonly mosqueId = input.required<string>();
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(MosqueAdminsApiService);
  readonly directory = inject(MosqueAdminDirectoryService);
  readonly isSuper = computed(() => this.auth.user()?.role === 'SuperAdmin');
  readonly scope = computed(() => {
    const owner = this.context.accountKey();
    return owner ? `${owner}:${this.auth.user()?.role}:${this.mosqueId()}` : null;
  });
  readonly result = linkedSignal(() => {
    this.scope();
    return null as AdminAssignmentPage | null;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly write = new WriteOperation(
    this.scope,
    () => this.isSuper() && !!this.scope() && !this.loading(),
    () => {
      this.result.set(null);
      if (this.context.selected()?.id === this.mosqueId()) this.context.clear();
    },
  );
  private readonly pages = new BehaviorSubject(1);
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.pages.next(1);
          this.write.reset();
          if (!owner) return EMPTY;
          return this.pages.pipe(
            switchMap((page) => {
              this.result.set(null);
              this.loading.set(true);
              const id = this.mosqueId();
              return this.api.assignments(id, page).pipe(
                tap((value) => {
                  if (owner !== this.scope()) return;
                  if (page > Math.max(1, value.totalPages)) {
                    this.pages.next(Math.max(1, value.totalPages));
                    return;
                  }
                  this.result.set(value);
                  this.loading.set(false);
                  this.write.reset(true);
                }),
                catchError((error) => {
                  if (owner === this.scope()) {
                    this.loading.set(false);
                    this.write.report(error);
                  }
                  return EMPTY;
                }),
              );
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
  }
  page(value: number) {
    if (
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked) &&
      value >= 1
    )
      this.pages.next(value);
  }
  assign(userId: string) {
    const id = this.mosqueId();
    this.write.run(
      () => this.api.assign(id, userId),
      () => this.page(1),
    );
  }
  end(assignmentId: string) {
    const id = this.mosqueId();
    this.write.run(
      () => this.api.end(id, assignmentId),
      () => this.page(this.pages.value),
    );
  }
}
