import { DOCUMENT } from '@angular/common';
import { DestroyRef, Injectable, inject } from '@angular/core';
import { Subject } from 'rxjs';
import { AuthContextChangedError, AuthFlowError } from './auth.models';

export interface SessionMarker {
  version: 1;
  epoch: string;
  phase: 'active' | 'pending' | 'blocked';
}

// This marker contains no token, account ID, name, role or permissions.
@Injectable({ providedIn: 'root' })
export class AuthSessionCoordinatorService {
  private readonly browser = inject(DOCUMENT).defaultView;
  private readonly key = 'quran-circles.auth.v1';
  private readonly lockName = 'quran-circles.auth';
  private readonly events = new Subject<SessionMarker | null>();
  private readonly storage: Storage | null;
  private readonly channel: BroadcastChannel | null;
  readonly changes = this.events.asObservable();
  readonly supported: boolean;

  constructor() {
    let storage: Storage | null = null;
    try {
      storage = this.browser?.localStorage ?? null;
    } catch {
      // Privacy restrictions can make storage unavailable.
    }
    this.storage = storage;
    this.supported = !!(
      storage &&
      this.browser?.location.protocol === 'https:' &&
      typeof navigator.locks?.request === 'function' &&
      typeof BroadcastChannel === 'function'
    );
    let channel: BroadcastChannel | null = null;
    try {
      if (this.supported) channel = new BroadcastChannel(this.lockName);
    } catch {
      this.supported = false;
    }
    this.channel = channel;
    const notify = () => {
      try {
        this.events.next(this.read());
      } catch {
        this.events.next(null);
      }
    };
    const onStorage = (event: StorageEvent) => {
      if (event.key === this.key || event.key === null) notify();
    };
    this.channel?.addEventListener('message', notify);
    this.browser?.addEventListener('storage', onStorage);
    this.browser?.addEventListener('pageshow', notify);
    this.browser?.document.addEventListener('visibilitychange', notify);
    inject(DestroyRef).onDestroy(() => {
      this.channel?.close();
      this.browser?.removeEventListener('storage', onStorage);
      this.browser?.removeEventListener('pageshow', notify);
      this.browser?.document.removeEventListener('visibilitychange', notify);
      this.events.complete();
    });
  }

  async exclusive<T>(action: () => Promise<T>): Promise<T> {
    if (!this.supported) {
      throw new AuthFlowError('افتح الواجهة عبر HTTPS بمتصفح حديث يسمح بالتخزين المحلي.');
    }
    return navigator.locks.request(this.lockName, action);
  }

  read(): SessionMarker | null {
    if (!this.storage) throw new AuthFlowError('تعذّر الوصول إلى إعدادات الجلسة المحلية.');
    const value = this.storage.getItem(this.key);
    if (value === null) return null;
    try {
      const marker: unknown = JSON.parse(value);
      if (
        typeof marker === 'object' &&
        marker !== null &&
        'version' in marker &&
        marker.version === 1 &&
        'epoch' in marker &&
        typeof marker.epoch === 'string' &&
        marker.epoch.length > 0 &&
        'phase' in marker &&
        typeof marker.phase === 'string' &&
        ['active', 'pending', 'blocked'].includes(marker.phase)
      )
        return marker as SessionMarker;
    } catch {
      // A corrupt marker cannot authorize an automatic cookie refresh.
    }
    throw new AuthFlowError('تعذّر التحقق من حالة الجلسة المحلية. سجّل الدخول من جديد.');
  }

  initial(): SessionMarker {
    return this.read() ?? this.write({ version: 1, epoch: crypto.randomUUID(), phase: 'active' });
  }

  beginLogin(): SessionMarker {
    return this.write({ version: 1, epoch: crypto.randomUUID(), phase: 'pending' });
  }

  pending(epoch: string): void {
    const current = this.read();
    if (current?.epoch !== epoch || current.phase !== 'active') throw new AuthContextChangedError();
    this.write({ ...current, phase: 'pending' });
  }

  complete(epoch: string): void {
    const current = this.read();
    if (current?.epoch !== epoch || current.phase !== 'pending')
      throw new AuthContextChangedError();
    this.write({ ...current, phase: 'active' });
  }

  block(): SessionMarker {
    return this.write({ version: 1, epoch: crypto.randomUUID(), phase: 'blocked' });
  }

  matches(epoch: string): boolean {
    try {
      const marker = this.read();
      return marker?.epoch === epoch && marker.phase !== 'blocked';
    } catch {
      return false;
    }
  }

  private write(marker: SessionMarker): SessionMarker {
    if (!this.storage) throw new AuthFlowError('تعذّر حفظ حالة الخروج محلياً.');
    this.storage.setItem(this.key, JSON.stringify(marker));
    // The receiver reads the marker; no credentials are broadcast.
    this.channel?.postMessage('changed');
    return marker;
  }
}
