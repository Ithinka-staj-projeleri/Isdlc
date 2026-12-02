import { Component, input, output } from '@angular/core';
import { DateOnlyPipe } from '../../../shared/pipes/date-only.pipe';
import { WorkItemGroup, WorkItemListItem } from '../models/work-item';
import {
    WorkItemAssigneesComponent, WorkItemAttachmentCountComponent, WorkItemLabelsComponent, WorkItemLockComponent,
    WorkItemPriorityComponent, WorkItemStatusComponent,
} from '../work-item-marks.component';

/**
 * The board view: one column per status. Dragging a card to another column changes its status; the list component
 * sends the change, so the board and the list share the menu, the selection and the bulk result.
 */
@Component({
    selector: 'app-work-item-board',
    imports: [
        DateOnlyPipe, WorkItemStatusComponent, WorkItemPriorityComponent, WorkItemLockComponent, WorkItemLabelsComponent,
        WorkItemAssigneesComponent, WorkItemAttachmentCountComponent,
    ],
    templateUrl: './work-item-board.component.html',
    styleUrl: './work-item-board.component.scss',
})
export class WorkItemBoardComponent {
    /** The status groups, every status in order. */
    readonly groups = input.required<WorkItemGroup[]>();
    readonly selected = input<ReadonlySet<number>>(new Set());
    readonly draggable = input(false);

    readonly open = output<number>();
    readonly menu = output<{ event: MouseEvent; item: WorkItemListItem }>();
    readonly dragStarted = output<{ event: DragEvent; item: WorkItemListItem }>();
    readonly dropped = output<{ event: DragEvent; group: WorkItemGroup }>();
}
