import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { AuthService } from '../../core/auth/auth.service';
import { roleLabels } from '../../core/auth/auth.models';
import { MosqueContextService } from '../../core/mosque-context.service';
import { IconComponent } from '../../shared/icon.component';
import { ThemeToggleComponent } from '../../shared/theme-toggle.component';

@Component({
  selector: 'app-admin-layout',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    ButtonModule,
    DrawerModule,
    IconComponent,
    ThemeToggleComponent,
  ],
  templateUrl: './admin-layout.component.html',
  styleUrl: './admin-layout.component.scss',
})
export class AdminLayoutComponent {
  protected readonly auth = inject(AuthService);
  protected readonly mosqueContext = inject(MosqueContextService);
  protected readonly roleLabels = roleLabels;
  protected readonly menuVisible = signal(false);

  protected closeMenu(): void {
    this.menuVisible.set(false);
  }
}
