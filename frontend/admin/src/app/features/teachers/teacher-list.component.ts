import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TeacherDirectoryService } from './teacher-directory.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';

@Component({
  selector: 'app-teacher-list',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  providers: [TeacherDirectoryService],
  templateUrl: './teacher-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class TeacherListComponent {
  readonly directory = inject(TeacherDirectoryService);
  status(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ isActive: value === '' ? null : value === 'true' });
  }
  gender(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ gender: value === '1' ? 1 : value === '2' ? 2 : null });
  }
  sort(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({
      sortBy: value === 'fullName' ? 'fullName' : 'createdAt',
      sortDirection: value === 'fullName' ? 'asc' : 'desc',
    });
  }
  size(event: Event) {
    this.directory.page(1, Number((event.target as HTMLSelectElement).value));
  }
}
