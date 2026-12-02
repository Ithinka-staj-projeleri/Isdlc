import { AuditLog } from '../../audit/models/audit-log';
import { historyLine } from './work-item-history';

function log(entityType: string, action: AuditLog['action'], changes: AuditLog['changes']): AuditLog {
    return {
        id: 1, entityType, entityId: 9, recordCode: 'GRV-002', action, changes,
        performedBy: { id: 3, fullName: 'Ayşe Demir' }, performedAt: '2026-12-02T10:00:00Z',
    };
}

describe('historyLine', () => {
    it('words an added and a removed assignee and label', () => {
        expect(historyLine(log('WorkItemAssignee', 'Created', [
            { field: 'WorkItemId', oldValue: null, newValue: 'GRV-002' },
            { field: 'UserId', oldValue: null, newValue: 'Can Öztürk' },
        ]), 'GRV-002')?.text).toBe('Sorumlu ekledi: Can Öztürk');

        expect(historyLine(log('WorkItemLabel', 'Deleted', [
            { field: 'LabelId', oldValue: 'Geliştirme', newValue: null },
        ]), 'GRV-002')?.text).toBe('Etiketi kaldırdı: Geliştirme');
    });

    it('words a waiting link from either side', () => {
        const link = log('WorkItemDependency', 'Created', [
            { field: 'WorkItemId', oldValue: null, newValue: 'GRV-002' },
            { field: 'WaitsForId', oldValue: null, newValue: 'GRV-001' },
        ]);

        expect(historyLine(link, 'GRV-002')?.text).toBe('Bekleme bağlantısı ekledi: GRV-001 bitince başlayabilir');
        expect(historyLine(link, 'GRV-001')?.text).toBe('GRV-002 bu görevi beklemeye başladı');
    });

    it('lists the changed fields in Turkish, without the order and the time stamps', () => {
        const line = historyLine(log('WorkItem', 'Updated', [
            { field: 'Status', oldValue: 'Backlog', newValue: 'InProgress' },
            { field: 'SortOrder', oldValue: '1', newValue: '2' },
            { field: 'CompletedAt', oldValue: null, newValue: '2026-12-02T10:00:00Z' },
        ]), 'GRV-002');

        expect(line?.text).toBe('Değiştirdi');
        expect(line?.changes).toEqual([{ field: 'Durum', from: 'Bekleyen', to: 'Devam Ediyor' }]);
    });

    it('says the item was created', () => {
        expect(historyLine(log('WorkItem', 'Created', []), 'GRV-002')?.text).toBe('Görevi oluşturdu');
    });

    it('leaves out a change of the list order only', () => {
        expect(historyLine(log('WorkItem', 'Updated', [{ field: 'SortOrder', oldValue: '1', newValue: '3' }]), 'GRV-002')).toBeNull();
    });

    it('words an added and a removed attachment by its file name (B5)', () => {
        const added = { ...log('Attachment', 'Created', [{ field: 'FileName', oldValue: null, newValue: 'Kapsam.pdf' }]), recordCode: 'Kapsam.pdf' };
        expect(historyLine(added, 'GRV-002')?.text).toBe('Belge ekledi: Kapsam.pdf');

        const removed = { ...log('Attachment', 'Updated', [
            { field: 'RemovedAt', oldValue: null, newValue: '2026-12-02T10:05:00Z' },
            { field: 'RemovedById', oldValue: null, newValue: 'Ayşe Demir' },
        ]), recordCode: 'Kapsam.pdf' };
        expect(historyLine(removed, 'GRV-002')?.text).toBe('Belgeyi kaldırdı: Kapsam.pdf');
    });
});
