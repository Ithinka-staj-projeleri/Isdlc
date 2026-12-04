import { ProjectTemplateContent } from '../../work-items/models/project-template';

/** Longest process text the assistant takes (about 25 pages); a longer file is cut. */
export const MAX_TEMPLATE_SOURCE = 50_000;

/**
 * POST /api/v1/agents/template-draft — a project template drafted from a process text; nothing is saved.
 * Content is in the editor's shape, without labels. Name and description are null when the text gives none.
 */
export interface TemplateDraft {
    name: string | null;
    description: string | null;
    content: ProjectTemplateContent;
    /** What to check before saving: branches and loops the template cannot hold, values left out. */
    warnings: string[];
    modelName: string;
}

/** POST /api/v1/agents/document-text — a file's text; truncated when it was cut at MAX_TEMPLATE_SOURCE. */
export interface DocumentText {
    text: string;
    truncated: boolean;
}
