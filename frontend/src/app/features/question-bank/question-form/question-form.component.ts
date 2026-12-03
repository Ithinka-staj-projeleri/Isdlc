import { Component, computed, effect, input, output, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AnswerMode, REQUIREMENT_LABELS, Subcategory } from '../../../shared/question-bank/question-bank.models';
import { REQUEST_SOURCE_LABELS } from '../../projects/project-labels';
import {
  LEVEL_SECTIONS, LEVEL_SET, MAX_OPTIONS, QuestionEdit, RISK_SET, SaveQuestion, cleanQuestion, questionErrors, toSaveQuestion,
} from '../models/question-set-edit';

/**
 * The dialog of one question of a set (Faz 8 · B6-2): a new one (question null) or an existing one. Checks what it can
 * before saving; the page sends the request and passes the API's field errors back in serverErrors.
 */
@Component({
  selector: 'app-question-form',
  imports: [FormsModule],
  templateUrl: './question-form.component.html',
  styleUrl: './question-form.component.scss',
})
export class QuestionFormComponent {
  readonly question = input<QuestionEdit | null>(null);
  readonly setCode = input.required<string>();
  readonly answerMode = input.required<AnswerMode>();
  readonly saving = input(false);
  readonly serverErrors = input<Record<string, string[]>>({});

  readonly saved = output<SaveQuestion>();
  readonly cancelled = output<void>();

  protected readonly subcategories = Object.entries(REQUEST_SOURCE_LABELS) as [Subcategory, string][];
  protected readonly requirementLabels = REQUIREMENT_LABELS;
  protected readonly levelSections = LEVEL_SECTIONS;
  protected readonly maxOptions = MAX_OPTIONS;
  protected readonly isLevel = computed(() => this.setCode() === LEVEL_SET);
  protected readonly isRisk = computed(() => this.setCode() === RISK_SET);

  protected form: SaveQuestion = toSaveQuestion(null, 'SharedOptions', '');
  private readonly localErrors = signal<Record<string, string[]>>({});

  constructor() {
    // A new question (or another one) starts the form again.
    effect(() => {
      const question = this.question();
      const answerMode = this.answerMode();
      const setCode = this.setCode();
      untracked(() => {
        this.form = toSaveQuestion(question, answerMode, setCode);
        this.localErrors.set({});
      });
    });
    // The API's errors replace the ones found here.
    effect(() => {
      const errors = this.serverErrors();
      untracked(() => this.localErrors.set(errors));
    });
  }

  protected errorFor(field: string): string | null {
    return this.localErrors()[field]?.[0] ?? null;
  }

  /** How many answers chose the option; such an option cannot be removed (B6-2). */
  protected answersOf(optionId: number | undefined): number {
    return this.question()?.options.find(o => o.id === optionId)?.answerCount ?? 0;
  }

  protected addOption(): void {
    this.form.options = [...(this.form.options ?? []), { label: '', points: 0 }];
  }

  protected removeOption(index: number): void {
    this.form.options = (this.form.options ?? []).filter((_, i) => i !== index);
  }

  protected moveOption(index: number, delta: -1 | 1): void {
    const options = [...(this.form.options ?? [])];
    const to = index + delta;
    if (to < 0 || to >= options.length) return;
    [options[index], options[to]] = [options[to], options[index]];
    this.form.options = options;
  }

  protected submit(): void {
    const body = cleanQuestion(this.form, this.setCode());
    const errors = questionErrors(body, this.setCode());
    this.localErrors.set(errors);
    if (Object.keys(errors).length === 0) {
      this.saved.emit(body);
    }
  }
}
