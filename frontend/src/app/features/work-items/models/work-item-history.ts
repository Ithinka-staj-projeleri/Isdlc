import { displayValue, fieldLabel } from '../../audit/audit-labels';
import { AuditLog } from '../../audit/models/audit-log';

/** One line of a work item's history, as the panel shows it: who, what, and the changed fields. */
export interface HistoryLine {
    id: number;
    who: string;
    when: string;
    text: string;
    changes: { field: string; from: string; to: string }[];
}

/** Fields that follow from another change (the status) or that only the list order uses. */
const HIDDEN_FIELDS = new Set(['SortOrder', 'CompletedAt', 'CanceledAt', 'Code']);

/**
 * A row of GET .../audit-logs?workItemId= worded for the item's panel (Faz 8 · B4). The API has already turned ids
 * into names and codes; a link row is a person, a label or another item added or removed. null for a change that
 * touched only hidden fields (moving the item in the list), which the panel leaves out.
 */
export function historyLine(log: AuditLog, itemCode: string): HistoryLine | null {
    const base = { id: log.id, who: log.performedBy.fullName, when: log.performedAt, changes: [] };
    const removed = log.action === 'Deleted';
    const value = (field: string) => {
        const change = log.changes.find(c => c.field === field);
        return (removed ? change?.oldValue : change?.newValue) ?? '—';
    };

    switch (log.entityType) {
        case 'WorkItemAssignee':
            return { ...base, text: `${removed ? 'Sorumluyu çıkardı' : 'Sorumlu ekledi'}: ${value('UserId')}` };
        case 'WorkItemLabel':
            return { ...base, text: `${removed ? 'Etiketi kaldırdı' : 'Etiket ekledi'}: ${value('LabelId')}` };
        case 'WorkItemDependency': {
            const waiting = value('WorkItemId');
            const awaited = value('WaitsForId');
            if (waiting === itemCode) {
                return {
                    ...base,
                    text: removed ? `Bekleme bağlantısını kaldırdı: ${awaited}` : `Bekleme bağlantısı ekledi: ${awaited} bitince başlayabilir`,
                };
            }
            return { ...base, text: removed ? `${waiting} artık bu görevi beklemiyor` : `${waiting} bu görevi beklemeye başladı` };
        }
        // Attachments are never deleted: adding is Created, removing an update that sets RemovedAt (karar 13a).
        case 'Attachment': {
            const name = log.recordCode ?? 'belge';
            if (log.action === 'Created') return { ...base, text: `Belge ekledi: ${name}` };
            return log.changes.some(c => c.field === 'RemovedAt' && c.newValue !== null)
                ? { ...base, text: `Belgeyi kaldırdı: ${name}` }
                : null;
        }
    }

    if (log.action === 'Created') {
        return { ...base, text: 'Görevi oluşturdu' };
    }

    const changes = log.changes
        .filter(c => !HIDDEN_FIELDS.has(c.field))
        .map(c => ({
            field: fieldLabel(log.entityType, c.field),
            from: displayValue(log.entityType, c.field, c.oldValue),
            to: displayValue(log.entityType, c.field, c.newValue),
        }));
    return changes.length === 0 ? null : { ...base, text: 'Değiştirdi', changes };
}
