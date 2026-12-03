import { QuestionEdit, bandResultLabel, cleanQuestion, moveId, questionErrors, rangesAreContiguous, toSaveQuestion } from './question-set-edit';

function question(overrides: Partial<QuestionEdit> = {}): QuestionEdit {
  return {
    id: 7, code: 'custom/001', no: 1, order: 1, subcategory: null, section: '1', group: null, topic: null, text: 'Kapsam belli mi?',
    requirement: null, expectedInfo: null, riskDescription: null, suggestedAction: null, reference: null, isActive: true,
    answerCount: 2, options: [{ id: 70, label: 'Belli', points: 10, answerCount: 2 }, { id: 71, label: 'Değil', points: 0, answerCount: 0 }],
    ...overrides,
  };
}

describe('question set editing', () => {
  it('a new question starts empty: section 1 in the level set, two options only where questions have their own', () => {
    const level = toSaveQuestion(null, 'QuestionOptions', 'level');
    expect(level.section).toBe('1');
    expect(level.options).toEqual([{ label: '', points: 0 }, { label: '', points: 0 }]);
    expect(level.isActive).toBe(true);

    const risk = toSaveQuestion(null, 'SharedOptions', 'risk-analysis');
    expect(risk.section).toBeNull();
    expect(risk.options).toBeNull();
  });

  it('an existing question keeps its option ids, so they are updated and not added again', () => {
    expect(toSaveQuestion(question(), 'QuestionOptions', 'level').options).toEqual([
      { id: 70, label: 'Belli', points: 10 }, { id: 71, label: 'Değil', points: 0 },
    ]);
  });

  it('cleaning trims texts, empties blanks and drops the topic outside risk analysis', () => {
    const body = { ...toSaveQuestion(null, 'SharedOptions', 'request-analysis'), text: '  Hedef? ', group: '  ', topic: 'Konu' };

    expect(cleanQuestion(body, 'request-analysis')).toMatchObject({ text: 'Hedef?', group: null, topic: null });
    expect(cleanQuestion(body, 'risk-analysis').topic).toBe('Konu');
  });

  it('checks the text, the level section and two to twenty options with points 0–100', () => {
    const level = (changes: object) => questionErrors({ ...toSaveQuestion(question(), 'QuestionOptions', 'level'), ...changes }, 'level');

    expect(level({})).toEqual({});
    expect(level({ text: ' ' })['text']).toEqual(['Soru metni zorunludur.']);
    expect(level({ section: '3' })['section']).toEqual(['Bölüm 1 ya da 2 olmalıdır.']);
    expect(level({ options: [{ label: 'A', points: 1 }] })['options']).toEqual(['En az 2, en çok 20 seçenek girilmelidir.']);
    expect(level({ options: [{ label: 'A', points: 1 }, { label: '', points: 1 }] })['options']).toEqual(['Seçenek adı zorunludur.']);
    expect(level({ options: [{ label: 'A', points: 101 }, { label: 'B', points: 1 }] })['options'])
      .toEqual(['Puan 0 ile 100 arasında bir tam sayı olmalıdır.']);
    expect(questionErrors({ ...toSaveQuestion(null, 'SharedOptions', 'risk-analysis'), text: 'Soru?' }, 'risk-analysis')).toEqual({});
  });

  it('ranges follow each other with no gap or overlap', () => {
    expect(rangesAreContiguous([{ min: 1, max: 20 }, { min: 21, max: 40 }])).toBe(true);
    expect(rangesAreContiguous([{ min: 1, max: 20 }, { min: 22, max: 40 }])).toBe(false);
    expect(rangesAreContiguous([{ min: 1, max: 20 }, { min: 20, max: 40 }])).toBe(false);
    expect(rangesAreContiguous([{ min: 5, max: 1 }])).toBe(false);
    expect(rangesAreContiguous([{ min: null, max: 1 }])).toBe(false);
    expect(rangesAreContiguous([])).toBe(false);
  });

  it('band results read as on the forms', () => {
    expect(bandResultLabel('level', '2')).toBe('Seviye 2');
    expect(bandResultLabel('level', '10d')).toBe('10 gün');
    expect(bandResultLabel('customer-fit', 'NotFit')).toBe('Uygun değil');
    expect(bandResultLabel('risk-analysis', 'Hafif')).toBe('Hafif');
  });

  it('moving swaps with the neighbour and stays put at either end', () => {
    expect(moveId([1, 2, 3], 2, -1)).toEqual([2, 1, 3]);
    expect(moveId([1, 2, 3], 2, 1)).toEqual([1, 3, 2]);
    const ids = [1, 2, 3];
    expect(moveId(ids, 1, -1)).toBe(ids);
    expect(moveId(ids, 3, 1)).toBe(ids);
  });
});
