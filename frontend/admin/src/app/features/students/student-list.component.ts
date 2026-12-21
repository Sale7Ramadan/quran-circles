import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { StudentDirectoryService } from './student-directory.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';

@Component({
  selector: 'app-student-list',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  providers: [StudentDirectoryService],
  templateUrl: './student-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class StudentListComponent {
  readonly directory = inject(StudentDirectoryService);
  accountStatus(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ isActive: value === '' ? null : value === 'true' });
  }
  membershipStatus(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ status: value === '1' ? 1 : value === '2' ? 2 : null });
  }
  gender(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ gender: value === '1' ? 1 : value === '2' ? 2 : null });
  }
  education(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ educationLevelId: value === '' ? null : Number(value) });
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
