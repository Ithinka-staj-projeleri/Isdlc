import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { PaginationComponent } from '../../../shared/components/pagination/pagination.component';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { OPEN_PROJECT_STATUSES, PROJECT_STATUSES, PROJECT_STATUS_LABELS, ProjectStatus } from '../../../shared/models/project-status';
import { PROJECT_STATUS_TONES } from '../../projects/project-labels';
import { ImprovementFormComponent } from '../improvement-form/improvement-form.component';
import {
    IMPROVEMENT_PRIORITY_LABELS,
    IMPROVEMENT_PRIORITY_TONES,
    IMPROVEMENT_SOURCE_LABELS,
    Improvement,
    ImprovementListItem,
} from '../models/process-improvement';
import { ProcessImprovementService } from '../process-improvement.service';

const PAGE_SIZE = 20;

/** Menu → Süreç İyileştirme: the proposals, newest first, with "+ Yeni öneri". */
@Component({
    selector: 'app-improvement-list',
    imports: [DatePipe, RouterLink, EmptyStateComponent, PaginationComponent, StatusBadgeComponent, ImprovementFormComponent],
    templateUrl: './improvement-list.component.html',
    styleUrl: './improvement-list.component.scss',
})
export class ImprovementListComponent {
    private readonly service = inject(ProcessImprovementService);
    private readonly router = inject(Router);

    protected readonly sourceLabels = IMPROVEMENT_SOURCE_LABELS;
    protected readonly priorityLabels = IMPROVEMENT_PRIORITY_LABELS;
    protected readonly priorityTones = IMPROVEMENT_PRIORITY_TONES;
    protected readonly statusLabels = PROJECT_STATUS_LABELS;
    protected readonly statusTones = PROJECT_STATUS_TONES;
    protected readonly pageSize = PAGE_SIZE;

    /** "Açık öneriler" is every status that takes records (Değerlendirmede, Planlandı, Devam Ediyor). */
    protected readonly statusOptions: { value: string; label: string }[] = [
        { value: 'open', label: 'Açık öneriler' },
        { value: '', label: 'Tüm öneriler' },
        ...PROJECT_STATUSES.map(s => ({ value: s, label: PROJECT_STATUS_LABELS[s] })),
    ];

    protected readonly status = signal('open');
    protected readonly page = signal(1);
    protected readonly creating = signal(false);

    protected readonly improvements = rxResource({
        params: () => ({ status: this.status(), page: this.page() }),
        stream: ({ params }) => this.service.list({
            status: params.status === 'open' ? OPEN_PROJECT_STATUSES
                : params.status ? [params.status as ProjectStatus] : undefined,
            page: params.page,
            pageSize: PAGE_SIZE,
        }),
    });

    protected onStatusChange(value: string): void {
        this.status.set(value);
        this.page.set(1);
    }

    /** "3 / 5": completed among the work items that are not canceled; null without work items. */
    protected progressText(item: ImprovementListItem): string | null {
        return item.workItems.total > 0 ? `${item.workItems.completed} / ${item.workItems.total}` : null;
    }

    protected open(id: number): void {
        this.router.navigate(['/process-improvements', id]);
    }

    protected onCreated(improvement: Improvement): void {
        this.creating.set(false);
        this.open(improvement.id);
    }
}
