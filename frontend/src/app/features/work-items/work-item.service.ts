import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { EMPTY, Observable, expand, map, reduce } from 'rxjs';
import { showsFieldErrors } from '../../core/http/problem-details';
import { PagedResult } from '../../shared/models/paged-result';
import { MyWorkItem, MyWorkItemFilter } from './models/my-work-item';
import {
    BulkResult, BulkWorkItems, Milestone, SaveMilestone, SaveWorkItem, WorkItem, WorkItemFilter, WorkItemListItem,
} from './models/work-item';

/** The API's largest page; the board needs every item, so the pages are read one after another. */
const PAGE_SIZE = 100;

/** Work items and milestones of a project. Contract: docs/work-items.md → 4.1–4.3 */
@Injectable({ providedIn: 'root' })
export class WorkItemService {
    private readonly http = inject(HttpClient);

    /** Every item that matches, in milestone order, then item order. */
    listAll(projectId: number, filter: WorkItemFilter): Observable<WorkItemListItem[]> {
        const page = (number: number) => this.list(projectId, filter, number).pipe(map(result => ({ number, result })));

        return page(1).pipe(
            expand(({ number, result }) => number * PAGE_SIZE < result.totalCount ? page(number + 1) : EMPTY),
            reduce((all, { result }) => [...all, ...result.items], [] as WorkItemListItem[]),
        );
    }

    /** "Görevlerim": the signed-in user's items in every project (docs/work-items.md → 4.2a). */
    mine(filter: MyWorkItemFilter): Observable<PagedResult<MyWorkItem>> {
        let params = new HttpParams().set('page', filter.page).set('pageSize', filter.pageSize);
        for (const status of filter.status ?? []) {
            params = params.append('status', status);
        }
        if (filter.overdue) params = params.set('overdue', true);
        if (filter.includeFinished) params = params.set('includeFinished', true);
        if (filter.q?.trim()) params = params.set('q', filter.q.trim());
        return this.http.get<PagedResult<MyWorkItem>>('/api/v1/my-work-items', { params });
    }

    get(projectId: number, workItemId: number): Observable<WorkItem> {
        return this.http.get<WorkItem>(`${this.url(projectId)}/${workItemId}`);
    }

    /** The form shows 400 field errors itself. */
    create(projectId: number, body: SaveWorkItem): Observable<WorkItem> {
        return this.http.post<WorkItem>(this.url(projectId), body, { context: showsFieldErrors() });
    }

    update(projectId: number, workItemId: number, body: SaveWorkItem): Observable<WorkItem> {
        return this.http.put<WorkItem>(`${this.url(projectId)}/${workItemId}`, body, { context: showsFieldErrors() });
    }

    /** The menu and the board change items through here, one item or many (karar 7d). */
    bulk(projectId: number, body: BulkWorkItems): Observable<BulkResult> {
        return this.http.post<BulkResult>(`${this.url(projectId)}/bulk`, body);
    }

    /** One group's items in their new order; an item from another group moves into this one. */
    reorder(projectId: number, milestoneId: number | null, workItemIds: number[]): Observable<void> {
        return this.http.put<void>(`${this.url(projectId)}/order`, { milestoneId: milestoneId ?? 0, workItemIds });
    }

    addWaitsFor(projectId: number, workItemId: number, waitsForId: number): Observable<void> {
        return this.http.post<void>(`${this.url(projectId)}/${workItemId}/waits-for`, { waitsForId });
    }

    removeWaitsFor(projectId: number, workItemId: number, waitsForId: number): Observable<void> {
        return this.http.post<void>(`${this.url(projectId)}/${workItemId}/waits-for/${waitsForId}/remove`, {});
    }

    /** Active milestones in their order, then the inactive ones; each with its item counts. */
    milestones(projectId: number): Observable<Milestone[]> {
        return this.http.get<Milestone[]>(this.milestonesUrl(projectId));
    }

    createMilestone(projectId: number, body: SaveMilestone): Observable<Milestone> {
        return this.http.post<Milestone>(this.milestonesUrl(projectId), body, { context: showsFieldErrors() });
    }

    updateMilestone(projectId: number, milestoneId: number, body: SaveMilestone): Observable<Milestone> {
        return this.http.put<Milestone>(`${this.milestonesUrl(projectId)}/${milestoneId}`, body, { context: showsFieldErrors() });
    }

    /** Every active milestone of the project, in the new order. */
    reorderMilestones(projectId: number, milestoneIds: number[]): Observable<void> {
        return this.http.put<void>(`${this.milestonesUrl(projectId)}/order`, { milestoneIds });
    }

    setMilestoneActive(projectId: number, milestoneId: number, active: boolean): Observable<void> {
        return this.http.post<void>(`${this.milestonesUrl(projectId)}/${milestoneId}/${active ? 'activate' : 'deactivate'}`, {});
    }

    private list(projectId: number, filter: WorkItemFilter, page: number): Observable<PagedResult<WorkItemListItem>> {
        let params = new HttpParams().set('page', page).set('pageSize', PAGE_SIZE);
        if (filter.milestoneId !== undefined) params = params.set('milestoneId', filter.milestoneId);
        if (filter.labelId !== undefined) params = params.set('labelId', filter.labelId);
        if (filter.assigneeId !== undefined) params = params.set('assigneeId', filter.assigneeId);
        if (filter.q) params = params.set('q', filter.q);
        return this.http.get<PagedResult<WorkItemListItem>>(this.url(projectId), { params });
    }

    private url(projectId: number): string {
        return `/api/v1/projects/${projectId}/work-items`;
    }

    private milestonesUrl(projectId: number): string {
        return `/api/v1/projects/${projectId}/milestones`;
    }
}
