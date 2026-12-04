import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ATTACHMENT_MESSAGES, Attachment } from '../models/attachment';
import { WorkItemAttachmentsComponent } from './work-item-attachments.component';

// Cross test (PLANNING.md: Baran → Dide's modules, Faz 8 · B5): the "Belgeler" area of a work item against
// docs/work-items.md → 4.4, 6. Files wait for a new item and are sent at once for a saved one, refusals are shown under
// the file area, removing takes a second click and a read-only item only downloads.

const URL = '/api/v1/projects/7/work-items/5/attachments';

function attachment(id: number, fileName = `Belge ${id}.pdf`): Attachment {
    return {
        id, fileName, contentType: 'application/pdf', sizeBytes: 2048, createdBy: { id: 1, fullName: 'Elif Analist' },
        createdAt: '2026-11-04T12:00:00Z',
    };
}

function file(name: string, size?: number): File {
    const result = new File(['içerik'], name);
    if (size !== undefined) Object.defineProperty(result, 'size', { value: size });
    return result;
}

describe('WorkItemAttachmentsComponent (cross)', () => {
    let fixture: ComponentFixture<WorkItemAttachmentsComponent>;
    let http: HttpTestingController;
    let changes: number;

    function render(workItemId: number | null, attachments: Attachment[] = [], readOnly = false): void {
        fixture = TestBed.createComponent(WorkItemAttachmentsComponent);
        fixture.componentRef.setInput('projectId', 7);
        fixture.componentRef.setInput('workItemId', workItemId);
        fixture.componentRef.setInput('attachments', attachments);
        fixture.componentRef.setInput('readOnly', readOnly);
        changes = 0;
        fixture.componentInstance.changed.subscribe(() => changes++);
        fixture.detectChanges();
    }

    function el(): HTMLElement {
        return fixture.nativeElement as HTMLElement;
    }

    function choose(...files: File[]): void {
        const input = el().querySelector<HTMLInputElement>('input[type=file]')!;
        Object.defineProperty(input, 'files', { value: files, configurable: true });
        input.dispatchEvent(new Event('change'));
        fixture.detectChanges();
    }

    function button(text: string): HTMLButtonElement | undefined {
        return [...el().querySelectorAll<HTMLButtonElement>('button')].find(b => b.textContent?.trim() === text);
    }

    function errors(): string[] {
        return [...el().querySelectorAll('p.error')].map(p => p.textContent!.trim());
    }

    beforeEach(() => {
        TestBed.configureTestingModule({
            imports: [WorkItemAttachmentsComponent],
            providers: [provideHttpClient(), provideHttpClientTesting()],
        });
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('keeps accepted files of a new item for the form and sends nothing', () => {
        render(null);

        choose(file('Kapsam.pdf'), file('Plan.XLSX'));

        expect(fixture.componentInstance.pending().map(f => f.name)).toEqual(['Kapsam.pdf', 'Plan.XLSX']);
        expect(el().textContent).toContain('görev kaydedilince eklenecek');
        expect(el().textContent).not.toContain('Bu göreve belge eklenmemiş.');
        http.expectNone(() => true);
    });

    it('shows why each refused file of a new item was not taken, and keeps the accepted ones', () => {
        render(null);

        choose(file('Resim.png'), file('Boş.docx', 0), file('Büyük.pdf', 100 * 1024 * 1024 + 1), file('Tamam.doc'));

        expect(fixture.componentInstance.pending().map(f => f.name)).toEqual(['Tamam.doc']);
        expect(errors()).toEqual([
            `Resim.png: ${ATTACHMENT_MESSAGES.unsupported}`,
            `Boş.docx: ${ATTACHMENT_MESSAGES.empty}`,
            `Büyük.pdf: ${ATTACHMENT_MESSAGES.tooLarge}`,
        ]);
    });

    it('takes a pending file off with "Çıkar"', () => {
        render(null);
        choose(file('A.pdf'), file('B.pdf'));

        [...el().querySelectorAll<HTMLButtonElement>('button')].filter(b => b.textContent?.trim() === 'Çıkar')[0].click();
        fixture.detectChanges();

        expect(fixture.componentInstance.pending().map(f => f.name)).toEqual(['B.pdf']);
    });

    it('sends a file of a saved item at once in the "file" field and tells the item when it is added', () => {
        render(5);

        choose(file('Kapsam.pdf'));

        expect(el().textContent).toContain('Yükleniyor…');
        const req = http.expectOne(URL);
        expect(req.request.method).toBe('POST');
        expect((req.request.body as FormData).get('file')).toBeInstanceOf(File);
        req.flush(attachment(1, 'Kapsam.pdf'), { status: 201, statusText: 'Created' });
        fixture.detectChanges();

        expect(changes).toBe(1);
        expect(el().textContent).not.toContain('Yükleniyor…');
    });

    it('does not send a file the screen refuses', () => {
        render(5);

        choose(file('Makro.docm'));

        http.expectNone(URL);
        expect(errors()).toEqual([`Makro.docm: ${ATTACHMENT_MESSAGES.unsupported}`]);
    });

    it('shows the API\'s refusal of the file field under the file area', () => {
        render(5);
        choose(file('Kapsam.pdf'));

        http.expectOne(URL).flush(
            { title: 'Girilen bilgiler geçersiz.', status: 400, errors: { file: ['Dosya en fazla 100 MB olabilir.'] } },
            { status: 400, statusText: 'Bad Request' });
        fixture.detectChanges();

        expect(changes).toBe(0);
        expect(errors()).toEqual(['Kapsam.pdf: Dosya en fazla 100 MB olabilir.']);
        expect(el().textContent).not.toContain('Yükleniyor…');
    });

    it('shows the API\'s message when the project takes no records', () => {
        render(5);
        choose(file('Kapsam.pdf'));

        http.expectOne(URL).flush(
            { title: 'Çakışma', status: 409, detail: 'Bu projeye kayıt eklenemez.' },
            { status: 409, statusText: 'Conflict' });
        fixture.detectChanges();

        expect(errors()).toEqual(['Kapsam.pdf: Bu projeye kayıt eklenemez.']);
    });

    it('keeps one "Yükleniyor" row per file when two files have the same name', () => {
        render(5);
        choose(file('Kapsam.pdf'), file('Kapsam.pdf'));

        const [first, second] = http.match(URL);
        first.flush(attachment(1, 'Kapsam.pdf'));
        fixture.detectChanges();

        expect(el().querySelectorAll('.file-row.uploading')).toHaveLength(1);
        second.flush(attachment(2, 'Kapsam.pdf'));
        fixture.detectChanges();
        expect(el().querySelectorAll('.file-row.uploading')).toHaveLength(0);
        expect(changes).toBe(2);
    });

    it('removes an attachment only on the second click', () => {
        render(5, [attachment(3)]);

        button('Kaldır')!.click();
        fixture.detectChanges();
        http.expectNone(`${URL}/3/remove`);
        expect(button('Emin misiniz? Kaldır')).toBeDefined();

        button('Emin misiniz? Kaldır')!.click();
        const req = http.expectOne(`${URL}/3/remove`);
        expect(req.request.method).toBe('POST');
        req.flush(null, { status: 204, statusText: 'No Content' });
        fixture.detectChanges();

        expect(changes).toBe(1);
    });

    it('lists the attachments with their size and uploader, and says when there are none', () => {
        render(5, [attachment(3, 'Sözleşme.docx')]);
        expect(el().textContent).toContain('Sözleşme.docx');
        expect(el().textContent).toContain('2 KB');
        expect(el().textContent).toContain('Elif Analist');
        expect(el().querySelector('.kind')!.textContent).toBe('Word');

        render(5, []);
        expect(el().textContent).toContain('Bu göreve belge eklenmemiş.');
    });

    it('only downloads on a read-only item: no file area and no "Kaldır"', () => {
        render(5, [attachment(3)], true);

        expect(el().querySelector('input[type=file]')).toBeNull();
        expect(button('Kaldır')).toBeUndefined();
        expect(button('İndir')).toBeDefined();
    });

    it('downloads the file through the API with the session, not a plain link', () => {
        render(5, [attachment(3)]);
        const createObjectURL = vi.fn(() => 'blob:x');
        const revokeObjectURL = vi.fn();
        Object.assign(URL_API, { createObjectURL, revokeObjectURL });
        const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

        button('İndir')!.click();
        const req = http.expectOne(`${URL}/3`);
        expect(req.request.responseType).toBe('blob');
        req.flush(new Blob(['içerik']));

        expect(createObjectURL).toHaveBeenCalled();
        expect(click).toHaveBeenCalled();
        click.mockRestore();
    });
});

/** The browser's URL object (the file's own URL constant hides it). */
const URL_API = globalThis.URL as unknown as Record<string, unknown>;
