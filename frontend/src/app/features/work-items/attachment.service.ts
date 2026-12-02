import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { showsFieldErrors } from '../../core/http/problem-details';
import { Attachment } from './models/attachment';

/** A work item's attachments. Contract: docs/work-items.md → 4.4 */
@Injectable({ providedIn: 'root' })
export class AttachmentService {
    private readonly http = inject(HttpClient);

    /**
     * One file in the form field "file". With ownErrors the caller shows the 400 under the file area itself;
     * otherwise the error interceptor shows it (files sent after a new item is saved).
     */
    upload(projectId: number, workItemId: number, file: File, ownErrors = true): Observable<Attachment> {
        const body = new FormData();
        body.append('file', file, file.name);
        return this.http.post<Attachment>(this.url(projectId, workItemId), body,
            { context: ownErrors ? showsFieldErrors() : new HttpContext() });
    }

    /** The file itself. Fetched with the session's token, so it cannot be a plain link. */
    download(projectId: number, workItemId: number, attachmentId: number): Observable<Blob> {
        return this.http.get(`${this.url(projectId, workItemId)}/${attachmentId}`, { responseType: 'blob' });
    }

    /** Takes the attachment off the item; its record and file are kept (karar 13a). */
    remove(projectId: number, workItemId: number, attachmentId: number): Observable<void> {
        return this.http.post<void>(`${this.url(projectId, workItemId)}/${attachmentId}/remove`, {});
    }

    private url(projectId: number, workItemId: number): string {
        return `/api/v1/projects/${projectId}/work-items/${workItemId}/attachments`;
    }
}

/** Hands a downloaded file to the browser under its own name. */
export function saveBlob(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    // Revoked after the click has been handled, or some browsers cancel the download.
    setTimeout(() => URL.revokeObjectURL(url));
}
