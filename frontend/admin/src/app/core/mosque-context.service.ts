import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { AuthService } from './auth/auth.service';
import { AuthContextChangedError } from './auth/auth.models';

export interface SelectedMosque {
  id: string;
  name: string;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class MosqueContextService {
  private readonly auth = inject(AuthService);
  readonly accountKey = computed(() => {
    const user = this.auth.user();
    const session = this.auth.snapshot();
    return user && session && this.auth.isAdministrator()
      ? `${session.epoch}:${user.userId}:${user.sessionId}`
      : null;
  });
  // linkedSignal clears synchronously when the account/session changes, before effects run.
  private readonly selection = linkedSignal<string | null, SelectedMosque | null>({
    source: this.accountKey,
    computation: () => null,
  });
  readonly selected = this.selection.asReadonly();

  select(mosque: SelectedMosque, accountKey: string): void {
    if (!accountKey || accountKey !== this.accountKey()) throw new AuthContextChangedError();
    this.selection.set({ id: mosque.id, name: mosque.name, isActive: mosque.isActive });
  }

  clear(): void {
    this.selection.set(null);
  }
}
