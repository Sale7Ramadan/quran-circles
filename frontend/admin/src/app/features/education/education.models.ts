export type EducationKind = 'recitations' | 'revisions' | 'homeworks';
export const educationLabels: Record<EducationKind, string> = {
  recitations: 'التسميع',
  revisions: 'المراجعة',
  homeworks: 'الواجبات',
};
export interface EducationBase {
  id: string;
  studentId: string;
  studentName: string;
  mosqueId: string;
  circleId: string;
  circleName: string;
  enrollmentId: string;
  assignmentId: string;
  teacherId: string;
  teacherName: string;
  juzNumber: number;
  fromPage: number;
  toPage: number;
  pageCount: number;
  createdAt: string;
  updatedAt: string | null;
  isClosed: boolean;
  version: number;
}
export const recitationRatings: Record<number, string> = {
  1: 'ممتاز',
  2: 'جيد جداً',
  3: 'جيد',
  4: 'بحاجة لإعادة',
};
export interface Recitation extends EducationBase {
  recitationAt: string;
  rating: number | null;
  memorizationText: string | null;
  recitationText: string | null;
  notes: string | null;
}
export interface Revision extends EducationBase {
  revisionAt: string;
  rating: number | null;
  revisionText: string | null;
  notes: string | null;
}
export interface Homework extends EducationBase {
  description: string | null;
  dueDate: string | null;
}
export type EducationRecord = Recitation | Revision | Homework;
export interface EducationQuery {
  page: number;
  pageSize: number;
  enrollmentId: string | null;
  fromDate: string;
  toDate: string;
}
export interface EducationWrite {
  juzNumber?: number;
  fromPage?: number;
  toPage?: number;
  recitationAt?: string;
  revisionAt?: string;
  rating?: number | null;
  revisionText?: string | null;
  notes?: string | null;
  description?: string | null;
  dueDate?: string | null;
  version?: number;
}
export interface EducationTotals {
  recordCount: number;
  totalPages: number;
  uniquePages: number;
}
export interface StudentEducationSummary {
  studentId: string;
  mosqueId: string | null;
  recitations: EducationTotals;
  revisions: EducationTotals;
  homeworks: { recordCount: number; totalPages: number };
}
