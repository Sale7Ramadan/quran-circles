import { Component, effect, input, model, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { IconComponent } from '../icon.component';
import { ImageChange } from './image-change';

@Component({
  selector: 'app-image-picker',
  imports: [IconComponent],
  templateUrl: './image-picker.component.html',
  styleUrl: './image-picker.component.scss',
})
export class ImagePickerComponent {
  readonly libraryLabel = input<string>();
  readonly photo = input(false);
  readonly saved = input<Observable<Blob> | null>(null);
  readonly change = model<ImageChange>(null);
  readonly preview = signal('');
  readonly error = signal('');
  readonly selectionError = signal('');
  readonly confirming = signal(false);
  readonly loading = signal(false);

  constructor() {
    effect((onCleanup) => {
      const source = this.saved();
      const change = this.change();
      this.confirming.set(false);
      this.preview.set('');
      this.error.set('');
      this.loading.set(false);
      if (change === 'remove' || (!source && !change)) return;
      let url = '';
      const show = (blob: Blob) => {
        url = URL.createObjectURL(blob);
        this.preview.set(url);
        this.loading.set(false);
      };
      if (change) show(change);
      else this.loading.set(true);
      const request = change
        ? null
        : source?.subscribe({
            next: show,
            error: () => {
              this.loading.set(false);
              this.error.set('تعذّر عرض الصورة الحالية. أعد تحميل البيانات أو اختر صورة بديلة.');
            },
          });
      onCleanup(() => {
        request?.unsubscribe();
        if (url) URL.revokeObjectURL(url);
      });
    });
  }

  choose(input: HTMLInputElement) {
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    // An invalid replacement must never leave an older upload or deletion pending.
    this.change.set(null);
    this.confirming.set(false);
    this.selectionError.set('');
    if (!file.size || file.size > 5 * 1024 * 1024) {
      this.selectionError.set('اختر صورة غير فارغة لا تتجاوز 5 ميغابايت.');
      return;
    }
    if (
      !/\.(jpe?g|png|webp)$/i.test(file.name) ||
      !['image/jpeg', 'image/png', 'image/webp'].includes(file.type)
    ) {
      this.selectionError.set('اختر صورة بصيغة JPG أو PNG أو WebP.');
      return;
    }
    this.change.set(file);
  }
}
