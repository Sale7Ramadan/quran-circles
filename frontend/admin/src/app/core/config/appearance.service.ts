import { DOCUMENT, Injectable, inject, signal } from '@angular/core';

const preferenceKey = 'quran-circles.admin.appearance';

@Injectable({ providedIn: 'root' })
export class AppearanceService {
  private readonly document = inject(DOCUMENT);
  private readonly darkMode = signal(false);
  readonly dark = this.darkMode.asReadonly();

  initialize(): void {
    try {
      this.apply(this.document.defaultView?.localStorage.getItem(preferenceKey) === 'dark');
    } catch {
      this.apply(false);
    }
  }

  toggle(): void {
    const dark = !this.dark();
    this.apply(dark);
    try {
      this.document.defaultView?.localStorage.setItem(preferenceKey, dark ? 'dark' : 'light');
    } catch {
      // The current page can still change appearance when storage is unavailable.
    }
  }

  private apply(dark: boolean): void {
    this.document.documentElement.classList.toggle('app-dark', dark);
    this.darkMode.set(dark);
  }
}
