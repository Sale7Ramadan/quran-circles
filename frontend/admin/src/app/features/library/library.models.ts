export interface LibraryItem {
  id: string;
  displayOrder: number;
  version: number;
}
export interface Category extends LibraryItem {
  name: string;
  description: string | null;
  isActive: boolean;
}
export interface Lesson extends LibraryItem {
  categoryId: string;
  title: string;
  description: string | null;
  isPublished: boolean;
}
export interface Section extends LibraryItem {
  contentId: string;
  title: string;
  body: string | null;
}
export type Editor =
  | { kind: 'category'; item?: Category }
  | { kind: 'lesson'; item?: Lesson; categoryId: string }
  | { kind: 'section'; item?: Section; parent: Lesson; position: number };

export interface EditorValues {
  title: string;
  text: string | null;
  displayOrder: number;
  categoryId: string;
}
export type PublicationFilter = 'all' | 'draft' | 'published';

export function movedIds(sections: readonly Section[], index: number, delta: -1 | 1) {
  const to = index + delta;
  if (!sections[index] || !sections[to]) return null;
  const ids = sections.map((s) => s.id);
  [ids[index], ids[to]] = [ids[to], ids[index]];
  return ids;
}
