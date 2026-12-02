import { ATTACHMENT_MAX_BYTES, ATTACHMENT_MESSAGES, extensionOf, formatSize, kindOf, whyRejected } from './attachment';

// The same rules as the API (AttachmentRules); docs/work-items.md → 6.
describe('attachment rules', () => {
    const file = (name: string, size = 1024) => ({ name, size });

    it('accepts PDF, Word and Excel in any case', () => {
        for (const name of ['Kapsam.pdf', 'Plan.docx', 'Maliyet.xlsx', 'Eski.doc', 'Eski.xls', 'KAPSAM.PDF']) {
            expect(whyRejected(file(name))).toBeNull();
        }
    });

    it('refuses other types, files with macros and names without an extension', () => {
        for (const name of ['Resim.png', 'Makrolu.xlsm', 'Makrolu.docm', 'Arsiv.zip', 'uzantisiz', '.pdf']) {
            expect(whyRejected(file(name))).toBe(ATTACHMENT_MESSAGES.unsupported);
        }
    });

    it('refuses an empty file and one over 100 MB, but takes exactly 100 MB', () => {
        expect(whyRejected(file('Bos.pdf', 0))).toBe(ATTACHMENT_MESSAGES.empty);
        expect(whyRejected(file('Buyuk.pdf', ATTACHMENT_MAX_BYTES + 1))).toBe(ATTACHMENT_MESSAGES.tooLarge);
        expect(whyRejected(file('Sinir.pdf', ATTACHMENT_MAX_BYTES))).toBeNull();
    });

    it('checks the type before the size, like the API', () => {
        expect(whyRejected(file('Resim.png', ATTACHMENT_MAX_BYTES + 1))).toBe(ATTACHMENT_MESSAGES.unsupported);
    });

    it('refuses a name longer than 255 characters', () => {
        expect(whyRejected(file('a'.repeat(252) + '.pdf'))).toBe(ATTACHMENT_MESSAGES.nameTooLong);
        expect(whyRejected(file('a'.repeat(251) + '.pdf'))).toBeNull();
    });

    it('reads the extension in lower case', () => {
        expect(extensionOf('Rapor.Final.XLSX')).toBe('.xlsx');
        expect(extensionOf('uzantisiz')).toBe('');
    });

    it('names the kind of file for its mark', () => {
        expect(kindOf('a.pdf')).toBe('PDF');
        expect(kindOf('a.doc')).toBe('Word');
        expect(kindOf('a.xlsx')).toBe('Excel');
        expect(kindOf('a.txt')).toBe('Dosya');
    });

    it('writes sizes in Turkish number format', () => {
        expect(formatSize(820)).toBe('820 B');
        expect(formatSize(12.4 * 1024)).toBe('12,4 KB');
        expect(formatSize(3 * 1024 * 1024)).toBe('3 MB');
        expect(formatSize(3.15 * 1024 * 1024)).toBe('3,2 MB');
    });
});
