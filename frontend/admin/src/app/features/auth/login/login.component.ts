import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { AuthService } from '../../../core/auth/auth.service';

import { IconComponent } from '../../../shared/icon.component';
import { ThemeToggleComponent } from '../../../shared/theme-toggle.component';

@Component({
  selector: 'app-login',
  imports: [
    IconComponent,
    ThemeToggleComponent,
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    MessageModule,
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly form = new FormGroup({
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(256)],
    }),
  });

  protected async submit(): Promise<void> {
    if (this.auth.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const value = this.form.getRawValue();
    try {
      await this.auth.login(value.userName, value.password);
      this.form.controls.password.reset();
      await this.router.navigateByUrl(this.auth.isAdministrator() ? '/mosques' : '/forbidden');
    } catch {
      // The service supplies a safe Arabic message, never the submitted password.
      this.form.controls.password.reset();
    }
  }
}
