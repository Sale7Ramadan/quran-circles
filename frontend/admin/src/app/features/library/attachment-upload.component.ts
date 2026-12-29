import {
  Component,
  computed,
  DestroyRef,
  input,
  output,
  signal,
  inject,
  OnInit,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { LibraryApiService } from './library-api.service';
import { Section } from './library.models';
import { apiFailure } from '../../core/http/api-error';

export interface UploadRow {
  file: File;
  uploadId: string;
  state: 'ready' | 'sending' | 'saved' | 'failed' | 'invalid';
  message: string;
}

export function newUpload(file: File): UploadRow {
  const audio = /\.mp3$/i.test(file.name);
  const image = /\.(jpg|jpeg|webp|png)$/i.test(file.name);
  const max = audio ? 30 : 10;
  const message =
    !audio && !image
      ? 'صيغة غير مدعومة'
      : !file.size
        ? 'الملف فارغ'
        : file.size > max * 1024 * 1024
          ? 'يتجاوز ' + max + ' ميغابايت'
          : '';
  return { file, uploadId: crypto.randomUUID(), state: message ? 'invalid' : 'ready', message };
}

@Component({
  selector: 'app-attachment-upload',
  imports: [DialogModule, ButtonModule],
  templateUrl: './attachment-upload.component.html',
  styles: `
    .pick {
      display: grid;
      gap: 0.6rem;
      padding: 1rem;
      background: var(--app-primary-soft);
      border-radius: 0.5rem;
      margin-block: 1rem;
    }
    input {
      max-inline-size: 100%;
    }
    ul {
      list-style: none;
      padding: 0;
      max-block-size: 38vh;
      overflow: auto;
    }
    li {
      display: flex;
      gap: 0.55rem;
      align-items: center;
      flex-wrap: wrap;
      border-block-start: 1px solid var(--app-border);
      padding: 0.7rem 0.2rem;
      font-size: 0.85rem;
    }
    bdi {
      flex: 1;
      min-inline-size: 7rem;
      overflow-wrap: anywhere;
    }
    .saved {
      color: var(--app-primary);
    }
    .error {
      color: #923925;
    }
    .retry {
      background: none;
      color: var(--app-primary);
      text-decoration: underline;
      border: 0;
      cursor: pointer;
    }
  `,
})
export class AttachmentUploadComponent implements OnInit {
  readonly section = input.required<Section>();
  readonly closed = output<boolean>();
  private readonly api = inject(LibraryApiService);
  private readonly destroy = inject(DestroyRef);
  readonly rows = signal<UploadRow[]>([]);
  readonly busy = signal(false);
  readonly canStart = computed(() => this.rows().some((row) => row.state === 'ready'));
  readonly blocked = signal(false);
  readonly started = signal(false);
  private version = 0;
  ngOnInit() {
    this.version = this.section().version;
  }
  select(files: FileList | null) {
    if (!files || this.started()) return;
    this.rows.set(Array.from(files, newUpload));
  }
  start() {
    if (this.started() || this.busy()) return;
    this.started.set(true);
    this.next();
  }
  private next() {
    const item = this.rows().find((row) => row.state === 'ready');
    if (item && !this.blocked()) this.send(item);
  }
  private update(item: UploadRow, state: UploadRow['state'], message = '') {
    this.rows.update((rows) =>
      rows.map((row) => (row === item ? { ...row, state, message } : row)),
    );
  }
  retry(item: UploadRow) {
    if (item.state === 'failed' && this.rows().includes(item)) this.send(item);
  }
  private send(item: UploadRow) {
    if (this.busy() || this.blocked()) return;
    this.busy.set(true);
    this.update(item, 'sending');
    this.api
      .upload(this.section().id, this.version, item.file, item.uploadId)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (result) => {
          this.version = result.sectionVersion;
          this.finish(item, 'saved', 'تم الحفظ');
        },
        error: (error) => {
          const f = apiFailure(error);
          if ([401, 403, 404, 409].includes(f.status)) this.blocked.set(true);
          const message: Record<number, string> = {
            400: 'ملف تالف أو خارج حدود الأبعاد أو المدة.',
            409: 'تغيّر القسم أو تعارض المعرّف. أغلق النافذة لتحديث القائمة.',
            413: 'الملف أكبر من الحد المسموح.',
            415: 'صيغة الملف غير مقبولة.',
            503: 'تعذّر فحص الملف مؤقتاً.',
            0: 'لم يصل تأكيد الرفع.',
          };
          this.finish(
            item,
            [400, 413, 415].includes(f.status) ? 'invalid' : 'failed',
            message[f.status] ?? f.message,
          );
        },
      });
  }
  private finish(sent: UploadRow, state: UploadRow['state'], message: string) {
    this.rows.update((rows) =>
      rows.map((row) => (row.uploadId === sent.uploadId ? { ...row, state, message } : row)),
    );
    this.busy.set(false);
    // A lost reply may have advanced the section version. Recover it before sending the next file.
    if (state !== 'failed') this.next();
  }
  close() {
    if (!this.busy()) this.closed.emit(this.started());
  }
}
