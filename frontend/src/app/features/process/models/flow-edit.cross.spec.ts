import { CustomField } from '../../projects/custom-fields/custom-field';
import {
    BUILT_IN_FIELDS,
    FlowOrder,
    applyOrder,
    conditionFields,
    moveStage,
    moveStep,
    operatorTakesValue,
    orderOf,
    prerequisiteTakesValue,
    ruleValue,
    sameOrder,
} from './flow-edit';
import { ProcessFlow, ProcessStage, ProcessStep } from './process-stage';

// Cross tests for the flow editing screen (Faz 7 · A8, written by Baran for Dide's work; A10). They try what
// flow-edit.spec.ts leaves out: laying an unsaved order on the flow, telling whether the order changed, a whole round of
// moves, the edge values the rule form sends, and how each custom field type is offered.
// Contract: docs/configurability.md → Akış düzenleme, Atlama kuralları.

const step = (id: number): ProcessStep => ({
    id, code: String(id), order: id, text: `Adım ${id}`, isDecision: false, noBranchText: null,
    responsiblePermission: 'Analysis', approverPermission: null, noOutcome: null, noJumps: [], conditions: [],
    conditionLabels: [], prerequisites: [], isActive: true,
});

const stage = (id: number, stepIds: number[]): ProcessStage => ({
    id, order: id, title: `Bölüm ${id}`, shortTitle: `B${id}`, steps: stepIds.map(step), isActive: true,
});

const flow = (): ProcessFlow => ({
    id: 1, code: 'new-software-project', name: 'Yeni yazılım projesi', kind: 'Request', projectStageOrder: null,
    usedFor: 'NewRequest', isCustomized: false, rowVersion: 'AAAA',
    stages: [stage(1, [11, 12]), stage(2, [21]), stage(3, [])],
});

const field = (key: string, type: CustomField['type'], options: string[] = []): CustomField => ({
    id: 1, key, label: key.toUpperCase(), type, options, isRequired: false, helpText: null, order: 1, isActive: true,
});

describe('flow editing, cross tests (Faz 7 · A8)', () => {
    it('reads the order of the flow as it is, and sees no change in it', () => {
        const current = orderOf(flow());

        expect(current).toEqual({ stages: [{ id: 1, stepIds: [11, 12] }, { id: 2, stepIds: [21] }, { id: 3, stepIds: [] }] });
        expect(sameOrder(current, orderOf(flow()))).toBe(true);
    });

    it('sees a change after a move, and none after moving back ("Sırayı kaydet" only when needed)', () => {
        const start = orderOf(flow());
        const moved = moveStep(start, 12, 1);

        expect(sameOrder(start, moved)).toBe(false);
        expect(sameOrder(start, moveStep(moved, 12, -1))).toBe(true);
    });

    it('does not change the order it was given', () => {
        const start = orderOf(flow());
        const copy = JSON.parse(JSON.stringify(start)) as FlowOrder;

        moveStep(start, 12, 1);
        moveStep(start, 11, 1);
        moveStage(start, 2, -1);

        expect(start).toEqual(copy);
    });

    it('leaves the order alone for a step that is not in the flow', () => {
        const start = orderOf(flow());

        expect(moveStep(start, 999, 1)).toBe(start);
        expect(moveStage(start, 999, -1)).toBe(start);
    });

    it('walks a step through every stage to the end and stops there', () => {
        let order = orderOf(flow());
        for (let i = 0; i < 10; i++) {
            order = moveStep(order, 11, 1);
        }

        // 11 passed 12, then went into stage 2 after 21, then into the empty stage 3, and stopped at the flow's end.
        expect(order.stages.map(s => s.stepIds)).toEqual([[12], [21], [11]]);
    });

    it('lays an unsaved order on the flow, steps moved between stages included', () => {
        const f = flow();
        const order = moveStage(moveStep(orderOf(f), 21, -1), 3, -1);

        const stages = applyOrder(f, order);

        expect(stages.map(s => s.id)).toEqual([1, 3, 2]);
        expect(stages.map(s => s.steps.map(x => x.id))).toEqual([[11, 12, 21], [], []]);
        // The stage keeps its own fields; only its steps follow the order.
        expect(stages[0].title).toBe('Bölüm 1');
        expect(stages[0].steps[2].text).toBe('Adım 21');
    });

    it('drops ids the flow no longer has (a stage or step removed meanwhile)', () => {
        const order: FlowOrder = { stages: [{ id: 1, stepIds: [11, 77, 12] }, { id: 99, stepIds: [21] }, { id: 2, stepIds: [21] }] };

        const stages = applyOrder(flow(), order);

        expect(stages.map(s => s.id)).toEqual([1, 2]);
        expect(stages[0].steps.map(s => s.id)).toEqual([11, 12]);
    });

    it('sends rule values in the type the API expects, edge values too', () => {
        expect(ruleValue('Number', '2,5')).toBe(2.5);   // a Turkish decimal comma
        expect(ruleValue('Number', 0)).toBe(0);          // zero is a value, not "empty"
        expect(ruleValue('Number', 'iki')).toBeNull();
        expect(ruleValue('Boolean', false)).toBe(false);
        expect(ruleValue('Boolean', 'false')).toBe(false);
        expect(ruleValue('Boolean', 'evet')).toBeNull();
        expect(ruleValue('Text', '   ')).toBeNull();
        expect(ruleValue('Date', '2026-12-01')).toBe('2026-12-01');
        expect(ruleValue(undefined, 'Ege')).toBe('Ege'); // a field missing from the list (switched off) keeps its text
    });

    it('asks for a value only where the rule or prerequisite needs one', () => {
        expect(operatorTakesValue('Equals')).toBe(true);
        expect(operatorTakesValue('AtLeast')).toBe(true);
        expect(operatorTakesValue('IsSet')).toBe(false);
        expect(operatorTakesValue('IsNotSet')).toBe(false);
        expect(prerequisiteTakesValue('QuestionnaireComplete')).toBe(true);
        expect(prerequisiteTakesValue('DocumentApproved')).toBe(true);
        expect(prerequisiteTakesValue('MeetingExists')).toBe(false);
        expect(prerequisiteTakesValue('RequestFormComplete')).toBe(false);
    });

    it('offers every custom field type with the right kind, after the record fields', () => {
        const fields = conditionFields([
            field('bolge', 'Select', ['Ege', 'Marmara']),
            field('butce', 'Number'),
            field('teslim', 'Date'),
            field('onayli', 'Boolean'),
            field('not', 'Text'),
        ]);

        expect(fields.slice(0, BUILT_IN_FIELDS.length)).toEqual([...BUILT_IN_FIELDS]);
        expect(fields.slice(BUILT_IN_FIELDS.length).map(f => [f.field, f.name, f.type])).toEqual([
            ['custom:bolge', 'BOLGE', 'Choice'],
            ['custom:butce', 'BUTCE', 'Number'],
            ['custom:teslim', 'TESLIM', 'Date'],
            ['custom:onayli', 'ONAYLI', 'Boolean'],
            ['custom:not', 'NOT', 'Text'],
        ]);
        expect(fields.find(f => f.field === 'custom:bolge')?.options).toEqual([['Ege', 'Ege'], ['Marmara', 'Marmara']]);
        expect(fields.find(f => f.field === 'custom:butce')?.options).toBeUndefined();
    });
});
