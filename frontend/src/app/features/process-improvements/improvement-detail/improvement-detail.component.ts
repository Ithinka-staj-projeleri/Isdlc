import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { CopyLinkButtonComponent } from '../../../shared/components/copy-link-button/copy-link-button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { improvementLink, recordIdOf } from '../../../shared/models/record-link';
import { LocalDatePipe } from '../../../shared/pipes/local-date-pipe';
import { PROJECT_STATUS_LABELS } from '../../../shared/models/project-status';
import { AuditLogComponent } from '../../audit/audit-log/audit-log.component';
import { ProjectTimelineComponent } from '../../audit/project-timeline/project-timeline.component';
import { MeetingListComponent } from '../../meetings/meeting-list/meeting-list.component';
import { OpenIssueListComponent } from '../../open-issues/open-issue-list/open-issue-list.component';
import { ProjectStatusPanelComponent } from '../../projects/project-status-panel/project-status-panel.component';
import { WorkItemListComponent } from '../../work-items/work-item-list/work-item-list.component';
import { takesRecords } from '../../../shared/models/project-status';
import { PROJECT_STATUS_TONES } from '../../projects/project-labels';
import { ImprovementFormComponent } from '../improvement-form/improvement-form.component';
import { ImprovementSectionComponent } from '../improvement-section/improvement-section.component';
import {
    IMPROVEMENT_PRIORITY_LABELS,
    IMPROVEMENT_PRIORITY_TONES,
    IMPROVEMENT_SOURCE_LABELS,
    Improvement,
} from '../models/process-improvement';
import { ProcessImprovementService } from '../process-improvement.service';

type DetailTab =
    | 'proposal' | 'prioritization' | 'study' | 'pilot' | 'work-items' | 'timeline' | 'open-issues' | 'meetings' | 'history';

/**
 * A process improvement proposal: a summary on top and one tab per section. Work items, timeline, open issues, minutes
 * and history are the project screens' components: a proposal is a project record (ProjectKind.Improvement).
 * The chosen tab is kept in the URL (?tab=study).
 */
@Component({
    selector: 'app-improvement-detail',
    imports: [
        RouterLink,
        CopyLinkButtonComponent,
        LocalDatePipe,
        EmptyStateComponent,
        StatusBadgeComponent,
        ImprovementFormComponent,
        ImprovementSectionComponent,
        ProjectStatusPanelComponent,
        WorkItemListComponent,
        OpenIssueListComponent,
        MeetingListComponent,
        AuditLogComponent,
        ProjectTimelineComponent,
    ],
    templateUrl: './improvement-detail.component.html',
    styleUrl: './improvement-detail.component.scss',
})
export class ImprovementDetailComponent {
    private readonly route = inject(ActivatedRoute);
    private readonly router = inject(Router);
    private readonly service = inject(ProcessImprovementService);

    protected readonly statusLabels = PROJECT_STATUS_LABELS;
    protected readonly statusTones = PROJECT_STATUS_TONES;
    protected readonly sourceLabels = IMPROVEMENT_SOURCE_LABELS;
    protected readonly priorityLabels = IMPROVEMENT_PRIORITY_LABELS;
    protected readonly priorityTones = IMPROVEMENT_PRIORITY_TONES;

    protected readonly tabs: { key: DetailTab; label: string }[] = [
        { key: 'proposal', label: 'Öneri' },
        { key: 'prioritization', label: 'Önceliklendirme' },
        { key: 'study', label: 'Çalışma' },
        { key: 'pilot', label: 'Pilot' },
        { key: 'work-items', label: 'Görevler' },
        { key: 'timeline', label: 'Zaman Çizelgesi' },
        { key: 'open-issues', label: 'Açık Konular' },
        { key: 'meetings', label: 'Toplantı Tutanakları' },
        { key: 'history', label: 'Kayıt Geçmişi' },
    ];

    protected readonly id = toSignal(this.route.paramMap.pipe(map(params => Number(params.get('id')))), { requireSync: true });

    protected readonly tab = toSignal(
        this.route.queryParamMap.pipe(map(params => (params.get('tab') as DetailTab | null) ?? 'proposal')),
        { requireSync: true },
    );

    /** The record the tab opens: ?id=12 (Faz 5 · F8, docs/record-links.md). */
    protected readonly recordId = toSignal(this.route.queryParamMap.pipe(map(params => recordIdOf(params.get('id')))), {
        requireSync: true,
    });

    protected readonly link = computed(() => improvementLink(this.id()));

    protected readonly improvement = rxResource({
        params: () => ({ id: this.id() }),
        stream: ({ params }) => this.service.get(params.id),
    });

    /** The proposal when loaded. Reading a resource's value in the error state throws, so it is checked first. */
    protected readonly loaded = computed(() => (this.improvement.hasValue() ? this.improvement.value() : undefined));

    protected readonly notFound = computed(() => {
        const error = this.improvement.error();
        const cause = (error as { cause?: unknown } | undefined)?.cause ?? error;
        return cause instanceof HttpErrorResponse && cause.status === 404;
    });

    /** A proposal that takes no records (closed, postponed, rejected…) keeps its information as it was. */
    protected readonly readOnly = computed(() => { const i = this.loaded(); return !i || !takesRecords(i.status); });

    protected readonly editing = signal(false);

    protected selectTab(tab: DetailTab): void {
        this.router.navigate([], {
            relativeTo: this.route,
            queryParams: { tab: tab === 'proposal' ? null : tab, id: null },
            queryParamsHandling: 'merge',
        });
    }

    /** The tab closed the record it opened from the address, so a reload does not open it again. */
    protected clearRecordId(): void {
        if (this.recordId() === null) {
            return;
        }
        this.router.navigate([], {
            relativeTo: this.route,
            queryParams: { id: null },
            queryParamsHandling: 'merge',
            replaceUrl: true,
        });
    }

    /** A saved section or the edited proposal replaces the shown one without reloading. */
    protected onSaved(improvement: Improvement): void {
        this.editing.set(false);
        this.improvement.set(improvement);
    }
}
