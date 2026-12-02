import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { showsFieldErrors } from '../../core/http/problem-details';
import { Label, SaveLabel } from './models/label';

/** The company's labels. Contract: docs/work-items.md → 4.5 */
@Injectable({ providedIn: 'root' })
export class LabelService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = '/api/v1/labels';

    /** Inactive labels too unless activeOnly: a work item keeps showing a label that was deactivated later. */
    list(activeOnly = false): Observable<Label[]> {
        const params = activeOnly ? new HttpParams().set('activeOnly', 'true') : undefined;
        return this.http.get<Label[]>(this.baseUrl, { params });
    }

    /** Company administrator only; 409 when the name is taken. */
    create(body: SaveLabel): Observable<Label> {
        return this.http.post<Label>(this.baseUrl, body, { context: showsFieldErrors() });
    }

    update(id: number, body: SaveLabel): Observable<Label> {
        return this.http.put<Label>(`${this.baseUrl}/${id}`, body, { context: showsFieldErrors() });
    }
}
