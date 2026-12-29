import { ImagePickerComponent } from '../../shared/image-picker/image-picker.component';
import { ImageChange } from '../../shared/image-picker/image-change';
import { LibraryApiService } from './library-api.service';
import { Component, signal, computed, inject, input, output, OnInit } from '@angular/core';
import { ReactiveFormsModule, FormControl, FormGroup, Validators } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { Category, Editor, EditorValues } from './library.models';
import { ApiFailure } from '../../core/http/api-error';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';

@Component({
  selector: 'app-library-editor',
  imports: [
    ImagePickerComponent,
    DialogModule,
    ButtonModule,
    InputTextModule,
    ReactiveFormsModule,
    RequestFeedbackComponent,
  ],
  templateUrl: './library-editor.component.html',
  styles:
    'fieldset{min-inline-size:0;border:0;padding:0;margin:0} label{margin-block-end:1rem} input,select,textarea{margin-block-start:.35rem} .warning{color:var(--app-accent);font-size:.85rem;margin-block-end:1rem}',
})
export class LibraryEditorComponent implements OnInit {
  private readonly api = inject(LibraryApiService);
  readonly image = signal<ImageChange>(null);
  readonly savedImage = computed(() => {
    const e = this.editor();
    if (e.kind === 'category' && e.item?.hasImage) return this.api.image('category', e.item.id);
    if (e.kind === 'lesson' && e.item?.hasCover) return this.api.image('lesson', e.item.id);
    return null;
  });
  readonly editor = input.required<Editor>();
  readonly categories = input.required<Category[]>();
  readonly busy = input.required<boolean>();
  readonly failure = input<ApiFailure | null>();
  readonly saved = output<EditorValues>();
  readonly cancelled = output<void>();
  readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/)],
    }),
    text: new FormControl('', { nonNullable: true }),
    displayOrder: new FormControl<number | null>(0, [
      Validators.required,
      Validators.min(0),
      Validators.max(2147483647),
      Validators.pattern(/^\d+$/),
    ]),
    categoryId: new FormControl('', { nonNullable: true }),
  });
  readonly names = { category: 'تصنيف', lesson: 'درس', section: 'قسم' };
  ngOnInit() {
    const e = this.editor();
    if (e.kind === 'lesson') this.form.controls.categoryId.setValidators(Validators.required);
    this.form.reset({
      title: e.kind === 'category' ? (e.item?.name ?? '') : (e.item?.title ?? ''),
      text: e.kind === 'section' ? (e.item?.body ?? '') : (e.item?.description ?? ''),
      displayOrder: e.item?.displayOrder ?? (e.kind === 'section' ? e.position : 0),
      categoryId: e.kind === 'lesson' ? e.categoryId : '',
    });
  }
  submit() {
    this.form.markAllAsTouched();
    const v = this.form.getRawValue();
    if (this.busy() || this.form.invalid || v.displayOrder === null) return;
    this.saved.emit({
      ...v,
      image: this.image(),
      displayOrder: v.displayOrder,
      title: v.title.trim(),
      text: v.text.trim() || null,
    });
  }
}
