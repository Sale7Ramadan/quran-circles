import { Component, ElementRef, inject, input, signal, viewChild, OnDestroy } from '@angular/core';
import { Subscription } from 'rxjs';
import { LibraryApiService } from './library-api.service';
import { Attachment } from './library.models';

@Component({
  selector: 'app-library-audio',
  template: `
    @if (isPublic()) {
      <audio
        controls
        preload="none"
        [attr.aria-label]="label()"
        [src]="publicPath()"
        (error)="failed.set(true)"
      ></audio>
    } @else {
      <button type="button" [hidden]="started()" (click)="start()">استماع إلى التسجيل</button>
      <audio
        #player
        [hidden]="!started()"
        controls
        preload="none"
        [attr.aria-label]="label()"
        (error)="failed.set(true)"
      ></audio>
    }
    @if (failed()) {
      <small role="alert">تعذّر تشغيل الصوت. تحقّق من الاتصال ودعم المتصفح لتشغيل MP3.</small>
    }
  `,
  styles: `
    :host {
      display: block;
      inline-size: min(100%, 32rem);
    }
    audio {
      inline-size: 100%;
      max-inline-size: 100%;
      vertical-align: middle;
    }
    button {
      color: var(--app-primary);
      background: var(--app-primary-soft);
      font: inherit;
      border: none;
      border-radius: 0.4rem;
      padding: 0.65rem 1rem;
      cursor: pointer;
    }
  `,
})
export class LibraryAudioComponent implements OnDestroy {
  readonly item = input.required<Attachment>();
  readonly isPublic = input.required<boolean>();
  readonly label = input.required<string>();
  readonly failed = signal(false);
  readonly started = signal(false);
  private readonly player = viewChild<ElementRef<HTMLAudioElement>>('player');
  private readonly api = inject(LibraryApiService);
  private readonly subscriptions = new Subscription();
  private objectUrl = '';
  publicPath() {
    return '/api/v1/library/attachments/' + encodeURIComponent(this.item().id) + '/file';
  }

  // Requests for unpublished media must carry the usual admin Authorization header.
  start() {
    const audio = this.player()?.nativeElement;
    if (!audio || this.started()) return;
    const mime = 'audio/mpeg';
    if (typeof MediaSource === 'undefined' || !MediaSource.isTypeSupported(mime)) {
      this.failed.set(true);
      return;
    }
    this.started.set(true);
    const source = new MediaSource();
    const file = this.item();
    source.addEventListener(
      'sourceopen',
      () => {
        const buffer = source.addSourceBuffer(mime);
        let offset = 0;
        let waiting = false;
        const load = () => {
          if (source.readyState !== 'open' || this.failed() || this.subscriptions.closed) return;
          if (waiting || buffer.updating) return;
          if (offset === file.fileSizeBytes) {
            source.endOfStream();
            return;
          }
          // Limit prefetch while paused or far ahead of the playback head.
          const ranges = buffer.buffered;
          if (
            ranges.length &&
            (audio.paused || ranges.end(ranges.length - 1) - audio.currentTime > 45)
          )
            return;
          waiting = true;
          const end = Math.min(offset + 256 * 1024, file.fileSizeBytes) - 1;
          this.subscriptions.add(
            this.api.audioRange(file.id, offset, end).subscribe({
              next: (response) => {
                if (source.readyState !== 'open') return;
                if (
                  response.status !== 206 ||
                  !response.body ||
                  response.body.byteLength !== end - offset + 1
                ) {
                  this.failed.set(true);
                  return;
                }
                waiting = false;
                offset = end + 1;
                try {
                  buffer.appendBuffer(response.body);
                } catch {
                  this.failed.set(true);
                }
              },
              error: () => this.failed.set(true),
            }),
          );
        };
        buffer.addEventListener('updateend', load);
        audio.addEventListener('timeupdate', load);
        audio.addEventListener('play', load);
        this.subscriptions.add(() => {
          audio.removeEventListener('timeupdate', load);
          audio.removeEventListener('play', load);
          buffer.removeEventListener('updateend', load);
        });
        buffer.addEventListener('error', () => this.failed.set(true));
        load();
      },
      { once: true },
    );
    this.objectUrl = URL.createObjectURL(source);
    audio.src = this.objectUrl;
    void audio.play().catch(() => {
      if (audio.error) this.failed.set(true);
    });
  }
  ngOnDestroy() {
    this.subscriptions.unsubscribe();
    if (this.objectUrl) URL.revokeObjectURL(this.objectUrl);
  }
}
