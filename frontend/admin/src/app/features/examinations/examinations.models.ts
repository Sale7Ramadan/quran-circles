export interface ExaminationQuestion {
  id?: string;
  questionNumber: number;
  questionText: string | null;
  maxScore: number | null;
  obtainedScore: number | null;
  notes: string | null;
}
export interface ExaminationBase {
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
  title: string;
  examinationAt: string;
  result: 1 | 2;
  questionCount: number;
  percentage: number | null;
  isClosed: boolean;
  version: number;
}
export interface Examination extends ExaminationBase {
  notes: string | null;
  questions: ExaminationQuestion[];
  createdAt: string;
  updatedAt: string | null;
}
export interface ExaminationQuery {
  page: number;
  pageSize: number;
  enrollmentId: string | null;
  fromDate: string;
  toDate: string;
  result: 1 | 2 | null;
}
export interface ExaminationWrite {
  title: string;
  examinationAt?: string;
  result: 1 | 2;
  notes: string | null;
  questions: {
    questionNumber: number;
    questionText: string | null;
    maxScore: number | null;
    obtainedScore: number | null;
    notes: string | null;
  }[];
  version?: number;
}
export const examinationResults: Record<1 | 2, string> = { 1: 'ناجح', 2: 'راسب' };
