/** A label the company defines (karar 5). Contract: docs/work-items.md → 4.5 */
export interface Label {
    id: number;
    name: string;
    /** #RRGGBB */
    color: string;
    isActive: boolean;
}

export interface SaveLabel {
    name: string;
    color: string;
    /** Only when editing. */
    isActive?: boolean;
}

/** The colors offered in the form; any #RRGGBB can still be typed. */
export const LABEL_COLORS: readonly string[] = [
    '#6B7280', '#C2413B', '#D97706', '#B7791F', '#2D8A4E', '#0F7C74', '#2F63A8', '#7C3AED', '#DB2777',
];

/** Black or white text, whichever reads better on the label's color. */
export function labelTextColor(color: string): string {
    const match = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(color);
    if (!match) {
        return '#fff';
    }
    const [r, g, b] = match.slice(1).map(h => parseInt(h, 16));
    return 0.299 * r + 0.587 * g + 0.114 * b > 160 ? '#18242b' : '#fff';
}
