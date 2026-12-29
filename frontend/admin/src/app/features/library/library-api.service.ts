import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Page, PageChange } from '../../shared/scoped-read';
import { changeImage } from '../../shared/image-picker/image-change';
import {
  Attachment,
  ImageKind,
  UploadResult,
  Category,
  Lesson,
  Section,
  PublicationFilter,
  LibraryItem,
} from './library.models';

@Injectable({ providedIn: 'root' })
export class LibraryApiService {
  private readonly http = inject(HttpClient);
  private readonly root = '/api/v1/admin/library';
  private readonly options = { timeout: 15000 };

  private imagePath(kind: ImageKind, id: string) {
    const key = encodeURIComponent(id);
    return (
      this.root +
      (kind === 'category'
        ? '/categories/' + key + '/image'
        : kind === 'lesson'
          ? '/contents/' + key + '/cover'
          : '/attachments/' + key + '/file')
    );
  }
  image(kind: ImageKind, id: string) {
    return this.http.get(this.imagePath(kind, id), { responseType: 'blob', timeout: 30000 });
  }
  changeImage(kind: 'category' | 'lesson', record: LibraryItem, change: File | 'remove') {
    return changeImage<void>(this.http, this.imagePath(kind, record.id), record.version, change);
  }
  upload(sectionId: string, version: number, file: File, uploadId: string) {
    const body = new FormData();
    body.append('file', file);
    return this.http.post<UploadResult>(
      this.root + '/sections/' + encodeURIComponent(sectionId) + '/attachments',
      body,
      {
        headers: { 'X-Upload-Id': uploadId, 'X-Record-Version': String(version) },
        timeout: 180000,
      },
    );
  }
  orderAttachments(section: Section, attachmentIds: string[]) {
    return this.http.put<void>(
      this.root + '/sections/' + encodeURIComponent(section.id) + '/attachments/order',
      { sectionVersion: section.version, attachmentIds },
      this.options,
    );
  }
  removeAttachment(section: Section, item: Attachment) {
    return this.http.delete<void>(this.root + '/attachments/' + encodeURIComponent(item.id), {
      ...this.options,
      body: { version: section.version },
    });
  }
  audioRange(id: string, start: number, end: number) {
    return this.http.get(this.imagePath('attachment', id), {
      headers: { Range: 'bytes=' + start + '-' + end },
      observe: 'response',
      responseType: 'arraybuffer',
      timeout: 30000,
    });
  }

  categories() {
    return this.http.get<Category[]>(this.root + '/categories', this.options);
  }
  contents(categoryId: string, search: string, filter: PublicationFilter, paging: PageChange) {
    let params = new HttpParams().set('page', paging.page).set('pageSize', paging.pageSize);
    if (categoryId) params = params.set('categoryId', categoryId);
    if (search.trim()) params = params.set('search', search.trim());
    if (filter !== 'all') params = params.set('isPublished', filter === 'published');
    return this.http.get<Page<Lesson>>(this.root + '/contents', { ...this.options, params });
  }
  lesson(id: string) {
    return this.http.get<Lesson>(this.root + '/contents/' + encodeURIComponent(id), this.options);
  }
  sections(id: string) {
    return this.http.get<Section[]>(
      this.root + '/contents/' + encodeURIComponent(id) + '/sections',
      this.options,
    );
  }
  saveCategory(
    item: Category | undefined,
    body: Pick<Category, 'name' | 'description' | 'displayOrder'>,
  ) {
    const url = this.root + '/categories';
    return item
      ? this.http.patch<Category>(
          url + '/' + encodeURIComponent(item.id),
          { ...body, version: item.version },
          this.options,
        )
      : this.http.post<Category>(url, body, this.options);
  }
  activate(item: Category) {
    return this.http.patch<Category>(
      this.root + '/categories/' + encodeURIComponent(item.id),
      { version: item.version, isActive: !item.isActive },
      this.options,
    );
  }
  saveLesson(
    item: Lesson | undefined,
    body: Pick<Lesson, 'title' | 'description' | 'categoryId' | 'displayOrder'>,
  ) {
    const url = this.root + '/contents';
    return item
      ? this.http.patch<Lesson>(
          url + '/' + encodeURIComponent(item.id),
          { ...body, version: item.version },
          this.options,
        )
      : this.http.post<Lesson>(url, body, this.options);
  }
  publish(item: Lesson) {
    const action = item.isPublished ? 'unpublish' : 'publish';
    return this.http.post<Lesson>(
      this.root + '/contents/' + encodeURIComponent(item.id) + '/' + action,
      { version: item.version },
      this.options,
    );
  }
  saveSection(
    parent: Lesson,
    item: Section | undefined,
    body: Pick<Section, 'title' | 'body' | 'displayOrder'>,
  ) {
    return item
      ? this.http.patch<Section>(
          this.root + '/sections/' + encodeURIComponent(item.id),
          { ...body, version: item.version },
          this.options,
        )
      : this.http.post<Section>(
          this.root + '/contents/' + encodeURIComponent(parent.id) + '/sections',
          { ...body, contentVersion: parent.version },
          this.options,
        );
  }
  reorder(parent: Lesson, sectionIds: string[]) {
    return this.http.put<void>(
      this.root + '/contents/' + encodeURIComponent(parent.id) + '/sections/order',
      { sectionIds, contentVersion: parent.version },
      this.options,
    );
  }
  remove(resource: 'contents' | 'sections' | 'categories', item: LibraryItem) {
    return this.http.delete<void>(this.root + '/' + resource + '/' + encodeURIComponent(item.id), {
      ...this.options,
      body: { version: item.version },
    });
  }
}
