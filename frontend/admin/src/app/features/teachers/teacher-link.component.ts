import { Component, computed, inject, linkedSignal } from '@angular/core';
import { toObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { WriteOperation } from '../../shared/write-operation';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { TeachersApiService } from './teachers.api';

@Component({
  selector: 'app-teacher-link',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  templateUrl: './teacher-link.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class TeacherLinkComponent {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(TeachersApiService);
  private readonly router = inject(Router);
  readonly mosque = this.context.selected;
  readonly scope = computed(() => {
    const account = this.context.accountKey(),
      mosque = this.mosque();
    return account && mosque ? `${account}:${this.auth.user()?.role}:${mosque.id}` : null;
  });
  readonly ready = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly form = new FormGroup({
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    relationshipConfirmed: new FormControl(false, {
      nonNullable: true,
      validators: [Validators.requiredTrue],
    }),
  });
  readonly write = new WriteOperation(
    this.scope,
    () => this.ready(),
    () => {
      this.ready.set(false);
      this.form.reset();
    },
  );
  constructor() {
    toObservable(this.scope)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.form.reset();
        this.write.reset();
        this.ready.set(!!this.scope());
      });
  }
  link() {
    this.form.markAllAsTouched();
    const mosqueId = this.mosque()?.id;
    if (!mosqueId || this.form.invalid) return;
    const value = this.form.getRawValue();
    this.write.run(
      () => this.api.link(mosqueId, value.userName, value.relationshipConfirmed),
      (linked) => {
        this.form.reset();
        this.ready.set(false);
        void this.router.navigate(['/teachers', linked.id]);
      },
    );
  }
}
