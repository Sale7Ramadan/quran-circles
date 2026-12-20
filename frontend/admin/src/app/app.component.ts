import { Component, inject } from '@angular/core';
import { AuthService } from './core/auth/auth.service';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    @if (auth.initializing()) {
      <main class="session-loading" role="status">جارٍ التحقق من الجلسة…</main>
    } @else {
      <router-outlet />
    }
  `,
  styles: '.session-loading { padding: 4rem 1.5rem; text-align: center; }',
})
export class AppComponent {
  protected readonly auth = inject(AuthService);
  constructor() {
    void this.auth.initialize();
  }
}
