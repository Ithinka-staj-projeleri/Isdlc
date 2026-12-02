import { UserSummary } from '../../../shared/models/user-summary';

/** A file added to a work item (Faz 8 · B3/B5). Contract: docs/work-items.md → 4.4, 5, 6. */
export interface Attachment {
    id: number;
    fileName: string;
    contentType: string;
    sizeBytes: number;
    createdBy: UserSummary;
    createdAt: string;
}

/** The same limit and types as the API (AttachmentRules); the API checks again. */
export const ATTACHMENT_MAX_BYTES = 100 * 1024 * 1024;

export const ATTACHMENT_EXTENSIONS = ['.pdf', '.docx', '.xlsx', '.doc', '.xls'] as const;

/** For the file picker's accept attribute. */
export const ATTACHMENT_ACCEPT = ATTACHMENT_EXTENSIONS.join(',');

export const ATTACHMENT_MESSAGES = {
    unsupported: 'Yalnızca PDF, Excel ve Word dosyaları eklenebilir.',
    tooLarge: 'Dosya en fazla 100 MB olabilir.',
    empty: 'Dosya boş.',
    nameTooLong: 'Dosya adı en fazla 255 karakter olabilir.',
} as const;

/** The file's extension in lower case, with the dot; '' when it has none. */
export function extensionOf(fileName: string): string {
    const dot = fileName.lastIndexOf('.');
    return dot <= 0 ? '' : fileName.slice(dot).toLowerCase();
}

/** Why the file cannot be added, checked in the API's order (name, type, empty, size); null when it can. */
export function whyRejected(file: { name: string; size: number }): string | null {
    if (file.name.trim().length > 255) return ATTACHMENT_MESSAGES.nameTooLong;
    if (!(ATTACHMENT_EXTENSIONS as readonly string[]).includes(extensionOf(file.name))) return ATTACHMENT_MESSAGES.unsupported;
    if (file.size <= 0) return ATTACHMENT_MESSAGES.empty;
    return file.size > ATTACHMENT_MAX_BYTES ? ATTACHMENT_MESSAGES.tooLarge : null;
}

/** A short type mark for the list: PDF, Word or Excel. */
export function kindOf(fileName: string): 'PDF' | 'Word' | 'Excel' | 'Dosya' {
    switch (extensionOf(fileName)) {
        case '.pdf': return 'PDF';
        case '.doc':
        case '.docx': return 'Word';
        case '.xls':
        case '.xlsx': return 'Excel';
        default: return 'Dosya';
    }
}

/** "820 B", "12,4 KB", "3,1 MB" in Turkish number format. */
export function formatSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    const format = (value: number) => value.toLocaleString('tr-TR', { maximumFractionDigits: 1 });
    return bytes < 1024 * 1024 ? `${format(bytes / 1024)} KB` : `${format(bytes / (1024 * 1024))} MB`;
}
