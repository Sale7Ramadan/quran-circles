import type { ImageChange } from '../../shared/image-picker/image-change';

export interface Attachment {
  id: string;
  sectionId: string;
  fileType: 'image' | 'audio';
  fileSizeBytes: number;
  displayOrder: number;
}
export interface UploadResult {
  attachment: Attachment;
  created: boolean;
  sectionVersion: number;
}
export type ImageKind = 'category' | 'lesson' | 'attachment';
export interface LibraryItem {
  id: string;
  displayOrder: number;
  version: number;
}
export interface Category extends LibraryItem {
  name: string;
  description: string | null;
  isActive: boolean;
  hasImage?: boolean;
}
export interface Lesson extends LibraryItem {
  categoryId: string;
  title: string;
  description: string | null;
  isPublished: boolean;
  hasCover?: boolean;
}
export interface Section extends LibraryItem {
  contentId: string;
  title: string;
  body: string | null;
  attachments?: Attachment[];
}
export type Editor =
  | { kind: 'category'; item?: Category }
  | { kind: 'lesson'; item?: Lesson; categoryId: string }
  | { kind: 'section'; item?: Section; parent: Lesson; position: number };

export interface EditorValues {
  image?: ImageChange;
  title: string;
  text: string | null;
  displayOrder: number;
  categoryId: string;
}
export type PublicationFilter = 'all' | 'draft' | 'published';

export function movedIds(sections: readonly { id: string }[], index: number, delta: -1 | 1) {
  const to = index + delta;
  if (!sections[index] || !sections[to]) return null;
  const ids = sections.map((s) => s.id);
  [ids[index], ids[to]] = [ids[to], ids[index]];
  return ids;
}
