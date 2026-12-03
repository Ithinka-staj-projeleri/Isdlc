import { UserSummary } from '../../../shared/models/user-summary';
import { MeetingType } from '../../meetings/models/meeting';
import { ProjectStatus } from '../../../shared/models/project-status';

export type TimelineEventKind = 'Created' | 'Status' | 'Meeting' | 'Decision' | 'RequirementApproved' | 'RiskClosed' | 'WorkItemCompleted';

/** GET /api/v1/projects/{projectId}/timeline — one thing that happened on the project. Contract: docs/audit-api.md */
export interface TimelineEvent {
    kind: TimelineEventKind;
    occurredAt: string;
    /** Only the day is known (a meeting): no time is shown. */
    dateOnly: boolean;
    performedBy: UserSummary;
    /** The meeting, open issue, requirement or risk the event is about. */
    recordId: number | null;
    /** The project code for Created and Status, otherwise the record's code (GRV-003, TT-002…). */
    recordCode: string;
    title: string;
    /** Only for Status: the new status. */
    status: ProjectStatus | null;
    meetingType: MeetingType | null;
    /** The meeting's summary or the status change's note. */
    note: string | null;
}
