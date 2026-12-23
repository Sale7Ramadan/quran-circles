import { Examination, ExaminationWrite } from './examinations.models';

export function localInput(instant: string) {
  const date = new Date(instant);
  return Number.isFinite(date.getTime())
    ? new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 23)
    : '';
}
export function instant(value: string) {
  const date = new Date(value);
  return value && Number.isFinite(date.getTime()) ? date.toISOString() : null;
}
export interface QuestionFormValue {
  questionNumber: number | null;
  questionText: string;
  maxScore: number | null;
  obtainedScore: number | null;
  notes: string;
}
export interface ExaminationFormValue {
  title: string;
  occurredAt: string;
  result: 1 | 2 | null;
  notes: string;
  questions: QuestionFormValue[];
}
export function emptyQuestion(number: number): QuestionFormValue {
  return {
    questionNumber: number,
    questionText: '',
    maxScore: null,
    obtainedScore: null,
    notes: '',
  };
}
export function recordForm(record: Examination | null): ExaminationFormValue {
  return {
    title: record?.title ?? '',
    occurredAt: record ? localInput(record.examinationAt) : '',
    result: record?.result ?? 1,
    notes: record?.notes ?? '',
    questions: record?.questions.length
      ? record.questions.map((q) => ({
          questionNumber: q.questionNumber,
          questionText: q.questionText ?? '',
          maxScore: q.maxScore,
          obtainedScore: q.obtainedScore,
          notes: q.notes ?? '',
        }))
      : [emptyQuestion(1)],
  };
}
export function scoresValid(question: QuestionFormValue) {
  const max = question.maxScore,
    obtained = question.obtainedScore;
  if (max === null && obtained === null) return true;
  return (
    max !== null &&
    obtained !== null &&
    Number.isFinite(max) &&
    Number.isFinite(obtained) &&
    max > 0 &&
    obtained >= 0 &&
    obtained <= max
  );
}
export function examinationBody(
  value: ExaminationFormValue,
  base: Examination | null,
): ExaminationWrite {
  const text = (v: string) => v.trim() || null;
  const body: ExaminationWrite = {
    title: value.title.trim(),
    result: value.result!,
    notes: text(value.notes),
    questions: value.questions.map((q) => ({
      questionNumber: q.questionNumber!,
      questionText: text(q.questionText),
      maxScore: q.maxScore,
      obtainedScore: q.obtainedScore,
      notes: text(q.notes),
    })),
  };
  if (value.occurredAt && (!base || value.occurredAt !== recordForm(base).occurredAt)) {
    const time = instant(value.occurredAt);
    if (time) body.examinationAt = time;
  } else if (base) body.examinationAt = base.examinationAt;
  return body;
}
