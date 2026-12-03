import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { showsFieldErrors } from '../../core/http/problem-details';
import { QuestionSet } from '../../shared/question-bank/question-bank.models';
import { QuestionSetEdit, SaveQuestion, UpdateQuestionSet } from './models/question-set-edit';

/**
 * Editing the company's question sets (company administrator). Every write returns the whole editing view.
 * Contract: docs/question-bank-api.md → B6-7
 */
@Injectable({ providedIn: 'root' })
export class QuestionSetEditService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/question-sets';

  listSets(): Observable<QuestionSet[]> {
    return this.http.get<QuestionSet[]>(this.baseUrl);
  }

  get(setCode: string): Observable<QuestionSetEdit> {
    return this.http.get<QuestionSetEdit>(`${this.url(setCode)}/edit`);
  }

  updateSet(setCode: string, body: UpdateQuestionSet): Observable<QuestionSetEdit> {
    return this.http.put<QuestionSetEdit>(this.url(setCode), body, { context: showsFieldErrors() });
  }

  addQuestion(setCode: string, body: SaveQuestion): Observable<QuestionSetEdit> {
    return this.http.post<QuestionSetEdit>(`${this.url(setCode)}/questions`, body, { context: showsFieldErrors() });
  }

  /** 409 when an option that has answers is left out. */
  updateQuestion(setCode: string, questionId: number, body: SaveQuestion): Observable<QuestionSetEdit> {
    return this.http.put<QuestionSetEdit>(`${this.url(setCode)}/questions/${questionId}`, body, { context: showsFieldErrors() });
  }

  reorder(setCode: string, questionIds: number[]): Observable<QuestionSetEdit> {
    return this.http.put<QuestionSetEdit>(`${this.url(setCode)}/order`, { questionIds });
  }

  private url(setCode: string): string {
    return `${this.baseUrl}/${encodeURIComponent(setCode)}`;
  }
}
