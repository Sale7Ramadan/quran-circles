import { Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

interface PreviewLevel {
  id: number;
  name: string;
  description: string;
  displayOrder: number;
  isActive: boolean;
}

@Component({
  selector: 'app-preview',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    DialogModule,
    InputNumberModule,
    InputTextModule,
    MessageModule,
    TableModule,
    TagModule,
  ],
  templateUrl: './preview.component.html',
  styleUrl: './preview.component.scss',
})
export class PreviewComponent {
  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
    }),
    displayOrder: new FormControl<number | null>(0, {
      validators: [Validators.required, Validators.min(0), Validators.max(1000)],
    }),
  });

  protected readonly validated = signal(false);
  protected readonly selectedLevel = signal<PreviewLevel | null>(null);
  protected readonly dialogVisible = signal(false);

  protected readonly levels: PreviewLevel[] = [
    {
      id: 1,
      name: 'مبتدئ',
      description: 'مثال لمرحلة تثبيت أساسيات القراءة.',
      displayOrder: 1,
      isActive: true,
    },
    {
      id: 2,
      name: 'متوسط',
      description: 'مثال لمرحلة متابعة الحفظ والمراجعة.',
      displayOrder: 2,
      isActive: true,
    },
    {
      id: 3,
      name: 'متقدم',
      description: 'مثال لمرحلة المراجعة والتثبيت.',
      displayOrder: 3,
      isActive: false,
    },
  ];

  protected validateForm(): void {
    this.form.markAllAsTouched();
    this.validated.set(this.form.valid);
  }

  protected resetForm(): void {
    this.form.reset({ name: '', displayOrder: 0 });
    this.validated.set(false);
  }

  protected showLevel(level: PreviewLevel): void {
    this.selectedLevel.set(level);
    this.dialogVisible.set(true);
  }
}
