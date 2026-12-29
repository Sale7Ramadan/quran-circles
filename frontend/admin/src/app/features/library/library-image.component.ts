import { Component, effect, inject, input, signal } from '@angular/core';
import { LibraryApiService } from './library-api.service';
import { ImageKind } from './library.models';

@Component({
  selector: 'app-library-image',
  template: `
    @if (url()) {
      <img [src]="url()" [alt]="alt()" (error)="failed.set(true)" />
    }
    @if (failed()) {
      <small role="alert">تعذّر عرض الصورة.</small>
    }
  `,
  styles: `
    :host {
      display: block;
      max-inline-size: 100%;
      margin-block: 0.7rem;
    }
    img {
      display: block;
      max-inline-size: 100%;
      max-block-size: 34rem;
      object-fit: contain;
      border-radius: var(--app-radius);
    }
    :host(.cover) img {
      max-block-size: 16rem;
      margin-inline: auto;
    }
    :host(.thumbnail) {
      margin: 0;
      flex: none;
    }
    :host(.thumbnail) img {
      inline-size: 3.25rem;
      block-size: 3.25rem;
      object-fit: cover;
    }
  `,
})
export class LibraryImageComponent {
  private readonly api = inject(LibraryApiService);
  readonly kind = input.required<ImageKind>();
  readonly id = input.required<string>();
  readonly alt = input.required<string>();
  readonly url = signal('');
  readonly failed = signal(false);
  constructor() {
    effect((cleanup) => {
      this.url.set('');
      this.failed.set(false);
      let src = '';
      const sub = this.api.image(this.kind(), this.id()).subscribe({
        next: (blob) => {
          src = URL.createObjectURL(blob);
          this.url.set(src);
        },
        error: () => this.failed.set(true),
      });
      cleanup(() => {
        sub.unsubscribe();
        if (src) URL.revokeObjectURL(src);
      });
    });
  }
}
