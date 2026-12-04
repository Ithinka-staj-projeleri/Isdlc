import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AgentService } from './agent.service';
import { AgentStatus } from './models/meeting-suggestions';

const STATUS_URL = '/api/v1/agents/status';

describe('AgentService', () => {
  let service: AgentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(AgentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function answer(status: AgentStatus): void {
    http.expectOne(STATUS_URL).flush(status);
  }

  it('turns transcription on without the text assistants (AI on, no data sharing)', () => {
    let enabled: boolean | undefined;
    service.transcriptionEnabled().subscribe(value => (enabled = value));

    answer({ meetingAssistantEnabled: false, riskAssistantEnabled: false, requestAssistantEnabled: false, transcriptionEnabled: true, templateAssistantEnabled: false });

    expect(enabled).toBe(true);
  });

  it('keeps transcription off when the API says so, whatever the text assistants', () => {
    let enabled: boolean | undefined;
    service.transcriptionEnabled().subscribe(value => (enabled = value));

    answer({ meetingAssistantEnabled: true, riskAssistantEnabled: true, requestAssistantEnabled: true, transcriptionEnabled: false, templateAssistantEnabled: true });

    expect(enabled).toBe(false);
  });

  it('counts a failed status check as everything off', () => {
    let enabled: boolean | undefined;
    service.transcriptionEnabled().subscribe(value => (enabled = value));

    http.expectOne(STATUS_URL).flush('kapalı', { status: 503, statusText: 'Service Unavailable' });

    expect(enabled).toBe(false);
  });

  it('sends the process text for a template draft', () => {
    service.draftTemplate('Önce talep alınır.').subscribe();

    const request = http.expectOne('/api/v1/agents/template-draft');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ sourceText: 'Önce talep alınır.' });
    request.flush({ name: null, description: null, content: { milestones: [], workItems: [], links: [] }, warnings: [], modelName: 'm' });
  });

  it('uploads the file under "file" to read its text', () => {
    const file = new File(['# Akış'], 'akis.md');
    service.readDocumentText(file).subscribe();

    const request = http.expectOne('/api/v1/agents/document-text');
    expect((request.request.body as FormData).get('file')).toBeInstanceOf(File);
    request.flush({ text: '# Akış', truncated: false });
  });
});
