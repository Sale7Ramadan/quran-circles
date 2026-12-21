import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MosqueAdminDirectoryService } from './mosque-admin-directory.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
@Component({
  selector: 'app-mosque-admin-list',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  providers: [MosqueAdminDirectoryService],
  templateUrl: './mosque-admin-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class MosqueAdminListComponent {
  readonly directory = inject(MosqueAdminDirectoryService);
  status(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ isActive: value === '' ? null : value === 'true' });
  }
  sort(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({
      sortBy: value === 'userName' ? 'userName' : 'createdAt',
      sortDirection: value === 'userName' ? 'asc' : 'desc',
    });
  }
  size(event: Event) {
    this.directory.page(1, Number((event.target as HTMLSelectElement).value));
  }
}
