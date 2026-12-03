import { MyWorkItem, myWorkItemLink } from './my-work-item';

function row(kind: 'Request' | 'Improvement'): MyWorkItem {
  return {
    project: { id: 7, code: kind === 'Request' ? '14' : 'SI-001', name: 'Depo', kind, status: 'Active' },
    id: 42, code: 'GRV-003', title: 'Stok ekranı', status: 'Todo', statusCategory: 'NotStarted', priority: 'None',
    dueDate: null, isOverdue: false, isBlocked: false, requiresApproval: false, milestoneName: null,
  };
}

describe('myWorkItemLink', () => {
  it('opens a project item on the project\'s Görevler tab with its panel', () => {
    expect(myWorkItemLink(row('Request'))).toEqual({ path: ['/projects', 7], query: { tab: 'work-items', id: 42 } });
  });

  it('opens an improvement proposal\'s item on the proposal page', () => {
    expect(myWorkItemLink(row('Improvement')).path).toEqual(['/process-improvements', 7]);
  });
});
