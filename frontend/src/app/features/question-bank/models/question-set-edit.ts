import { CUSTOMER_FIT_LABELS, CUSTOMER_FIT_SET, CustomerFitRating } from '../../assessment/models/assessment';
import { AnswerMode, OptionMeaning, QuestionRequirement, QuestionSet, Subcategory } from '../../../shared/question-bank/question-bank.models';

// Contract: docs/question-bank-api.md → Faz 8 · B6 (B6-7, B6-8a)

export interface SharedOptionEdit {
  id: number;
  code: string;
  label: string;
  meaning: OptionMeaning | null;
  isScored: boolean;
  requiresNote: boolean;
  answerCount: number;
}

export interface BandRangeEdit {
  min: number;
  max: number;
  result: string;
  priority: string | null;
}

export interface BandEdit {
  section: string | null;
  title: string;
  ranges: BandRangeEdit[];
}

export interface QuestionOptionEdit {
  id: number;
  label: string;
  points: number | null;
  answerCount: number;
}

export interface QuestionEdit {
  id: number;
  code: string;
  no: number;
  order: number;
  subcategory: Subcategory | null;
  section: string | null;
  group: string | null;
  topic: string | null;
  text: string;
  requirement: QuestionRequirement | null;
  expectedInfo: string | null;
  riskDescription: string | null;
  suggestedAction: string | null;
  reference: string | null;
  isActive: boolean;
  answerCount: number;
  options: QuestionOptionEdit[];
}

/** GET /question-sets/{setCode}/edit and the answer of every write. */
export interface QuestionSetEdit {
  set: QuestionSet;
  isCustomized: boolean;
  sharedOptions: SharedOptionEdit[];
  bands: BandEdit[];
  questions: QuestionEdit[];
}

export interface UpdateQuestionSet {
  sharedOptions?: { id: number; label: string; requiresNote: boolean }[];
  bands?: { section: string | null; ranges: { min: number; max: number }[] }[];
}

export interface QuestionOptionInput {
  /** Missing for a new option. */
  id?: number;
  label: string;
  points: number | null;
}

export interface SaveQuestion {
  subcategory: Subcategory | null;
  section: string | null;
  group: string | null;
  topic: string | null;
  text: string;
  requirement: QuestionRequirement | null;
  expectedInfo: string | null;
  riskDescription: string | null;
  suggestedAction: string | null;
  reference: string | null;
  options: QuestionOptionInput[] | null;
  isActive: boolean;
}

export const LEVEL_SET = 'level';
export const RISK_SET = 'risk-analysis';
export const MIN_OPTIONS = 2;
export const MAX_OPTIONS = 20;

/** What a shared option means for the summaries; fixed, only the label changes (B6-3). */
export const MEANING_LABELS: Record<OptionMeaning, string> = {
  Complete: 'Tamam',
  Partial: 'Kısmen',
  Open: 'Açık',
  Negative: 'Olumsuz',
  NotApplicable: 'Uygulanamaz',
};

/** The level set's two sections (B6-2). */
export const LEVEL_SECTIONS: { value: string; label: string }[] = [
  { value: '1', label: '1 · Doküman seviyesi' },
  { value: '2', label: '2 · Araştırma süresi' },
];

/** The form of a question: an existing one as it is, a new one empty (two options in a QuestionOptions set). */
export function toSaveQuestion(question: QuestionEdit | null, answerMode: AnswerMode, setCode: string): SaveQuestion {
  const ownOptions = answerMode === 'QuestionOptions';
  return {
    subcategory: question?.subcategory ?? null,
    section: question?.section ?? (setCode === LEVEL_SET ? '1' : null),
    group: question?.group ?? null,
    topic: question?.topic ?? null,
    text: question?.text ?? '',
    requirement: question?.requirement ?? null,
    expectedInfo: question?.expectedInfo ?? null,
    riskDescription: question?.riskDescription ?? null,
    suggestedAction: question?.suggestedAction ?? null,
    reference: question?.reference ?? null,
    options: !ownOptions
      ? null
      : question
        ? question.options.map(o => ({ id: o.id, label: o.label, points: o.points }))
        : [{ label: '', points: 0 }, { label: '', points: 0 }],
    isActive: question?.isActive ?? true,
  };
}

/** Trimmed texts, empty ones as null; topic only in risk analysis (the API does not keep it elsewhere). */
export function cleanQuestion(question: SaveQuestion, setCode: string): SaveQuestion {
  const clean = (value: string | null) => (value?.trim() ? value.trim() : null);
  return {
    ...question,
    section: clean(question.section),
    group: clean(question.group),
    topic: setCode === RISK_SET ? clean(question.topic) : null,
    text: question.text.trim(),
    expectedInfo: clean(question.expectedInfo),
    riskDescription: clean(question.riskDescription),
    suggestedAction: clean(question.suggestedAction),
    reference: clean(question.reference),
    options: question.options?.map(o => ({ ...o, label: o.label.trim() })) ?? null,
  };
}

/** The errors the screen can tell before saving; the API checks the same (B6-8). */
export function questionErrors(question: SaveQuestion, setCode: string): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  if (!question.text.trim()) errors['text'] = ['Soru metni zorunludur.'];
  if (setCode === LEVEL_SET && !LEVEL_SECTIONS.some(s => s.value === question.section?.trim())) {
    errors['section'] = ['Bölüm 1 ya da 2 olmalıdır.'];
  }
  if (question.options) {
    if (question.options.length < MIN_OPTIONS || question.options.length > MAX_OPTIONS) {
      errors['options'] = ['En az 2, en çok 20 seçenek girilmelidir.'];
    } else if (question.options.some(o => !o.label.trim())) {
      errors['options'] = ['Seçenek adı zorunludur.'];
    } else if (question.options.some(o => o.points === null || o.points < 0 || o.points > 100 || !Number.isInteger(o.points))) {
      errors['options'] = ['Puan 0 ile 100 arasında bir tam sayı olmalıdır.'];
    }
  }
  return errors;
}

/** Ranges in order, each going up, each starting right after the previous one (B6-4). */
export function rangesAreContiguous(ranges: { min: number | null; max: number | null }[]): boolean {
  return ranges.length > 0 && ranges.every((r, i) =>
    r.min !== null && r.max !== null && Number.isInteger(r.min) && Number.isInteger(r.max) && r.min <= r.max
    && (i === 0 || r.min === (ranges[i - 1].max ?? NaN) + 1));
}

/** A band's result as the forms show it: "Seviye 2", "5 gün", "Koşullu uygun"; others (risk degrees) as they are. */
export function bandResultLabel(setCode: string, result: string): string {
  if (setCode === LEVEL_SET) {
    const days = /^(\d+)d$/.exec(result);
    return days ? `${days[1]} gün` : `Seviye ${result}`;
  }
  if (setCode === CUSTOMER_FIT_SET) {
    return CUSTOMER_FIT_LABELS[result as CustomerFitRating] ?? result;
  }
  return result;
}

/** The ids with one moved up (-1) or down (+1); unchanged at either end. */
export function moveId(ids: number[], id: number, delta: -1 | 1): number[] {
  const from = ids.indexOf(id);
  const to = from + delta;
  if (from < 0 || to < 0 || to >= ids.length) {
    return ids;
  }
  const result = [...ids];
  [result[from], result[to]] = [result[to], result[from]];
  return result;
}
