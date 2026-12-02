import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { fieldErrorsOf } from '../../../core/http/problem-details';
import { DateOnlyPipe } from '../../../shared/pipes/date-only.pipe';
import { Milestone, SaveMilestone } from '../models/work-item';
import { WorkItemService } from '../work-item.service';

/**
 * The project's milestones (Proje Yönetimi, karar 20): add, edit, move up or down, deactivate and activate again.
 * A milestone is never deleted; its items stay in it when it is deactivated (docs/work-items.md → 4.1).
 */
@Component({
    selector: 'app-milestone-manager',
    imports: [FormsModule, DateOnlyPipe],
    templateUrl: './milestone-manager.component.html',
    styleUrl: './milestone-manager.component.scss',
})
export class MilestoneManagerComponent {
    private readonly service = inject(WorkItemService);

    readonly projectId = input.required<number>();
    readonly milestones = input<Milestone[]>([]);
    readonly changed = output<void>();
    readonly closed = output<void>();

    protected readonly active = computed(() => this.milestones().filter(m => m.isActive));
    protected readonly inactive = computed(() => this.milestones().filter(m => !m.isActive));

    /** undefined: no form; null: a new milestone; otherwise the one being edited. */
    protected readonly editing = signal<Milestone | null | undefined>(undefined);
    protected name = '';
    protected description = '';
    protected targetDate = '';
    protected readonly busy = signal(false);
    protected readonly errors = signal<Record<string, string[]>>({});

    protected total(m: Milestone): number {
        const c = m.counts;
        return c.waiting + c.notStarted + c.started + c.completed + c.canceled;
    }

    protected edit(m: Milestone | null): void {
        this.editing.set(m);
        this.name = m?.name ?? '';
        this.description = m?.description ?? '';
        this.targetDate = m?.targetDate ?? '';
        this.errors.set({});
    }

    protected errorFor(field: string): string | null {
        return this.errors()[field]?.[0] ?? null;
    }

    protected save(): void {
        const target = this.editing();
        if (target === undefined) {
            return;
        }
        if (!this.name.trim()) {
            this.errors.set({ name: ['Aşama adı zorunludur.'] });
            return;
        }

        const body: SaveMilestone = {
            name: this.name.trim(),
            description: this.description.trim() || null,
            targetDate: this.targetDate || null,
        };
        const request = target === null
            ? this.service.createMilestone(this.projectId(), body)
            : this.service.updateMilestone(this.projectId(), target.id, body);

        this.busy.set(true);
        request.subscribe({
            next: () => {
                this.busy.set(false);
                this.editing.set(undefined);
                this.changed.emit();
            },
            error: err => {
                this.busy.set(false);
                this.errors.set(fieldErrorsOf(err));
            },
        });
    }

    /** Swaps the milestone with its neighbour and sends every active milestone in the new order. */
    protected move(index: number, step: -1 | 1): void {
        const ids = this.active().map(m => m.id);
        const other = index + step;
        if (other < 0 || other >= ids.length) {
            return;
        }
        [ids[index], ids[other]] = [ids[other], ids[index]];
        this.run(this.service.reorderMilestones(this.projectId(), ids));
    }

    protected setActive(m: Milestone, active: boolean): void {
        this.run(this.service.setMilestoneActive(this.projectId(), m.id, active));
    }

    private run(request: ReturnType<WorkItemService['reorderMilestones']>): void {
        this.busy.set(true);
        request.subscribe({
            next: () => {
                this.busy.set(false);
                this.changed.emit();
            },
            error: () => this.busy.set(false),
        });
    }
}
