import { EducationKind, EducationRecord, EducationWrite } from './education.models';
// Same Madinah Hafs page map as Backend MushafReference (Tanzil metadata, CC-BY).
// https://tanzil.net/docs/Quran_Metadata
export const juzPages: readonly (readonly [number, number])[] = [
  [1, 21],
  [22, 41],
  [42, 62],
  [62, 81],
  [82, 101],
  [102, 121],
  [121, 141],
  [142, 161],
  [162, 181],
  [182, 201],
  [201, 221],
  [222, 241],
  [242, 261],
  [262, 281],
  [282, 301],
  [302, 321],
  [322, 341],
  [342, 361],
  [362, 381],
  [382, 401],
  [402, 421],
  [422, 441],
  [442, 461],
  [462, 481],
  [482, 502],
  [502, 521],
  [522, 541],
  [542, 561],
  [562, 581],
  [582, 604],
];
export function validRange(juz: number, from: number, to: number) {
  const range = juzPages[juz - 1];
  return (
    Number.isInteger(juz) &&
    Number.isInteger(from) &&
    Number.isInteger(to) &&
    !!range &&
    from <= to &&
    from >= range[0] &&
    to <= range[1]
  );
}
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
export function kindValue(value: string | null): EducationKind | null {
  return value === 'recitations' || value === 'revisions' || value === 'homeworks' ? value : null;
}
export interface EducationFormValue {
  juzNumber: number | null;
  fromPage: number | null;
  toPage: number | null;
  occurredAt: string;
  memorizationText: string;
  contentText: string;
  notes: string;
  description: string;
  dueDate: string;
}
export function recordForm(record: EducationRecord | null): EducationFormValue {
  return {
    juzNumber: record?.juzNumber ?? 1,
    fromPage: record?.fromPage ?? 1,
    toPage: record?.toPage ?? 1,
    occurredAt:
      record && 'recitationAt' in record
        ? localInput(record.recitationAt)
        : record && 'revisionAt' in record
          ? localInput(record.revisionAt)
          : '',
    memorizationText: record && 'memorizationText' in record ? (record.memorizationText ?? '') : '',
    contentText:
      record && 'recitationText' in record
        ? (record.recitationText ?? '')
        : record && 'revisionText' in record
          ? (record.revisionText ?? '')
          : '',
    notes: record && 'notes' in record ? (record.notes ?? '') : '',
    description: record && 'description' in record ? (record.description ?? '') : '',
    dueDate: record && 'dueDate' in record ? (record.dueDate ?? '') : '',
  };
}
export function educationBody(
  kind: EducationKind,
  value: EducationFormValue,
  base: EducationRecord | null,
): EducationWrite {
  const fields: EducationWrite = {
    juzNumber: value.juzNumber!,
    fromPage: value.fromPage!,
    toPage: value.toPage!,
  };
  const text = (v: string) => v.trim() || null;
  if (kind === 'homeworks') {
    fields.description = text(value.description);
    fields.dueDate = value.dueDate || null;
  } else {
    if (kind === 'recitations') {
      fields.memorizationText = text(value.memorizationText);
      fields.recitationText = text(value.contentText);
    } else fields.revisionText = text(value.contentText);
    fields.notes = text(value.notes);
    // Preserve the original sub-millisecond instant when its displayed value was untouched.
    if (value.occurredAt && (!base || value.occurredAt !== recordForm(base).occurredAt)) {
      const time = instant(value.occurredAt);
      if (time) {
        if (kind === 'recitations') fields.recitationAt = time;
        else fields.revisionAt = time;
      }
    }
  }
  if (!base) return fields;
  const patch: EducationWrite = { version: base.version };
  for (const key of Object.keys(fields) as (keyof EducationWrite)[]) {
    if (fields[key] !== (base as unknown as Record<string, unknown>)[key])
      Object.assign(patch, { [key]: fields[key] });
  }
  return patch;
}
