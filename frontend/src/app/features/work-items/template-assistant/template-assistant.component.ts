import { Component, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AgentService } from '../../agents/agent.service';
import { MAX_TEMPLATE_SOURCE, TemplateDraft } from '../../agents/models/template-draft';

/**
 * "Yapay zekâ ile oluştur" in the project template editor: the company's process, typed or read from a .txt, .md or
 * .docx file, becomes milestones, work items and links. The file's text is shown first so the person sees what is sent.
 * Hands the draft to the editor (drafted); nothing is saved here. Hidden when the AI service is off.
 * Contract: docs/work-items.md → "Yapay zekâ: metinden şablon taslağı".
 */
@Component({
    selector: 'app-template-assistant',
    imports: [FormsModule],
    templateUrl: './template-assistant.component.html',
    styleUrl: './template-assistant.component.scss',
})
export class TemplateAssistantComponent {
    private readonly agentService = inject(AgentService);

    /** The editor already has milestones or work items: the draft replaces them. */
    readonly hasContent = input(false);
    readonly drafted = output<TemplateDraft>();

    protected readonly enabled = toSignal(this.agentService.templateAssistantEnabled(), { initialValue: false });
    protected readonly maxSource = MAX_TEMPLATE_SOURCE;
    protected readonly accept = '.txt,.md,.docx';

    protected readonly source = signal('');
    protected readonly fileNote = signal<string | null>(null);
    protected readonly reading = signal(false);
    protected readonly busy = signal(false);
    protected readonly result = signal<TemplateDraft | null>(null);

    protected readFile(input: HTMLInputElement): void {
        const file = input.files?.[0];
        input.value = '';
        if (!file || this.reading()) {
            return;
        }

        this.reading.set(true);
        this.fileNote.set(null);
        this.agentService.readDocumentText(file).subscribe({
            next: document => {
                this.reading.set(false);
                this.source.set(document.text);
                this.fileNote.set(document.truncated
                    ? `${file.name} okundu; dosya uzun olduğu için ilk 50.000 karakteri alındı.`
                    : `${file.name} okundu. Metni gönderilmeden önce düzenleyebilirsiniz.`);
            },
            // The error interceptor shows the API's message (unsupported type, unreadable file...).
            error: () => this.reading.set(false),
        });
    }

    protected ask(): void {
        const source = this.source().trim();
        if (!source || this.busy()) {
            return;
        }

        this.busy.set(true);
        this.agentService.draftTemplate(source).subscribe({
            next: draft => {
                this.busy.set(false);
                this.result.set(draft);
                this.drafted.emit(draft);
            },
            error: () => this.busy.set(false),
        });
    }
}
