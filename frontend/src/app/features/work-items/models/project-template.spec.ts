import { ProjectTemplateContent, moveWorkItem, nextKey, withoutMilestone, withoutWorkItem } from './project-template';

function content(): ProjectTemplateContent {
    const item = (key: string, milestoneKey: string | null) => ({
        key, milestoneKey, title: key, description: null, priority: 'None' as const, requiresApproval: false, labelIds: [],
    });
    return {
        milestones: [{ key: 'm1', name: 'Analiz', description: null }, { key: 'm2', name: 'Test', description: null }],
        workItems: [item('w1', 'm1'), item('w2', 'm2'), item('w3', 'm1'), item('w4', null)],
        links: [{ workItemKey: 'w3', waitsForKey: 'w1' }, { workItemKey: 'w2', waitsForKey: 'w3' }],
    };
}

describe('project template editing', () => {
    it('nextKey skips the keys in use', () => {
        expect(nextKey('w', ['w1', 'w2'])).toBe('w3');
        expect(nextKey('m', ['m3'])).toBe('m2');
        expect(nextKey('m', ['m2', 'm1'])).toBe('m3');
    });

    it('removing an item removes its links', () => {
        const result = withoutWorkItem(content(), 'w3');

        expect(result.workItems.map(w => w.key)).toEqual(['w1', 'w2', 'w4']);
        expect(result.links).toEqual([]);
    });

    it('removing a milestone keeps its items without one', () => {
        const result = withoutMilestone(content(), 'm1');

        expect(result.milestones.map(m => m.key)).toEqual(['m2']);
        expect(result.workItems.filter(w => w.milestoneKey === null).map(w => w.key)).toEqual(['w1', 'w3', 'w4']);
    });

    it('moving an item swaps it with its neighbour in the same milestone only', () => {
        expect(moveWorkItem(content(), 'w3', -1).workItems.map(w => w.key)).toEqual(['w3', 'w2', 'w1', 'w4']);
        expect(moveWorkItem(content(), 'w1', -1).workItems.map(w => w.key)).toEqual(['w1', 'w2', 'w3', 'w4']);
        expect(moveWorkItem(content(), 'w4', 1).workItems.map(w => w.key)).toEqual(['w1', 'w2', 'w3', 'w4']);
    });
});
