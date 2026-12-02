import { Component, inject, input, model, output, signal } from '@angular/core';
import { fieldErrorsOf, problemOf } from '../../../core/http/problem-details';
import { LocalDatePipe } from '../../../shared/pipes/local-date-pipe';
import { AttachmentService, saveBlob } from '../attachment.service';
import { ATTACHMENT_ACCEPT, Attachment, formatSize, kindOf, whyRejected } from '../models/attachment';

/** A file that could not be added, with the reason shown under the file area. */
interface Refused {
    name: string;
    reason: string;
}

/**
 * "Belgeler" of a work item (Faz 8 · B5): add by dragging or choosing files, download, remove.
 * For a saved item a file is sent at once; for a new item the chosen files wait in `pending` and the form sends them
 * after the item is saved. Removing keeps the record and the file (karar 13a). Contract: docs/work-items.md → 4.4, 6.
 */
@Component({
    selector: 'app-work-item-attachments',
    imports: [LocalDatePipe],
    templateUrl: './work-item-attachments.component.html',
    styleUrl: './work-item-attachments.component.scss',
})
export class WorkItemAttachmentsComponent {
    private readonly service = inject(AttachmentService);

    readonly projectId = input.required<number>();
    /** null while the item is being added: files wait in `pending`. */
    readonly workItemId = input<number | null>(null);
    readonly attachments = input<Attachment[]>([]);
    readonly readOnly = input(false);
    /** Files chosen for a new item, sent by the form after saving. */
    readonly pending = model<File[]>([]);

    /** A file was added or removed on a saved item. */
    readonly changed = output<void>();

    protected readonly accept = ATTACHMENT_ACCEPT;
    protected readonly formatSize = formatSize;
    protected readonly kindOf = kindOf;

    protected readonly dragging = signal(false);
    /** Names of the files being sent. */
    protected readonly uploading = signal<string[]>([]);
    protected readonly refused = signal<Refused[]>([]);
    /** The attachment whose "Kaldır" waits for a second click. */
    protected readonly confirmingRemove = signal<number | null>(null);
    protected readonly busy = signal(false);

    protected onDragOver(event: DragEvent): void {
        if (this.readOnly()) return;
        event.preventDefault();
        this.dragging.set(true);
    }

    protected onDrop(event: DragEvent): void {
        event.preventDefault();
        this.dragging.set(false);
        if (!this.readOnly()) {
            this.add([...(event.dataTransfer?.files ?? [])]);
        }
    }

    protected onChosen(event: Event): void {
        const input = event.target as HTMLInputElement;
        this.add([...(input.files ?? [])]);
        // The same file can be chosen again after a refusal.
        input.value = '';
    }

    private add(files: File[]): void {
        const refused: Refused[] = [];
        const accepted = files.filter(file => {
            const reason = whyRejected(file);
            if (reason) refused.push({ name: file.name, reason });
            return reason === null;
        });
        this.refused.set(refused);

        const id = this.workItemId();
        if (id === null) {
            this.pending.update(list => [...list, ...accepted]);
            return;
        }
        accepted.forEach(file => this.send(id, file));
    }

    private send(workItemId: number, file: File): void {
        this.uploading.update(names => [...names, file.name]);
        this.service.upload(this.projectId(), workItemId, file).subscribe({
            next: () => {
                this.uploading.update(names => without(names, file.name));
                this.changed.emit();
            },
            error: err => {
                this.uploading.update(names => without(names, file.name));
                const reason = fieldErrorsOf(err)['file']?.[0] ?? problemOf(err)?.detail ?? 'Dosya eklenemedi.';
                this.refused.update(list => [...list, { name: file.name, reason }]);
            },
        });
    }

    protected removePending(index: number): void {
        this.pending.update(list => list.filter((_, i) => i !== index));
    }

    protected download(attachment: Attachment): void {
        const id = this.workItemId();
        if (id === null) return;
        // A failure is shown by the error interceptor.
        this.service.download(this.projectId(), id, attachment.id)
            .subscribe(blob => saveBlob(blob, attachment.fileName));
    }

    protected remove(attachment: Attachment): void {
        const id = this.workItemId();
        if (id === null || this.busy()) return;
        if (this.confirmingRemove() !== attachment.id) {
            this.confirmingRemove.set(attachment.id);
            return;
        }
        this.busy.set(true);
        this.service.remove(this.projectId(), id, attachment.id).subscribe({
            next: () => {
                this.busy.set(false);
                this.confirmingRemove.set(null);
                this.changed.emit();
            },
            error: () => {
                this.busy.set(false);
                this.confirmingRemove.set(null);
            },
        });
    }
}

function without(names: string[], name: string): string[] {
    const index = names.indexOf(name);
    return index < 0 ? names : [...names.slice(0, index), ...names.slice(index + 1)];
}
