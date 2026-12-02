# AGENTS.md — Ortak Geliştirme Yönergesi

Bu dosya projede çalışan bütün kodlama ajanları ve geliştiriciler için ortak kaynaktır.
Ajan her oturumun başında bu dosyayı okur. Bir kural değişirse önce bu dosya güncellenir.

## 1. Proje

ISDLC (Yazılım Geliştirme Yaşam Döngüsü) sürecini yöneten bir iş analizi platformu. Bir şirketin kendi akışlarıyla
başladı; birden fazla şirketin kendi akışlarıyla kullanabileceği bir platforma dönüştürülüyor (yön ve fazlar:
[PLANNING.md](PLANNING.md) → Yol haritası).

**Tasarım kuralı:** Şirkete özel bilgi (rol, akış, atlama koşulu, form alanı, soru listesi, doküman türü) koda gömülmez;
şablon ve veri olarak tutulur. Kodlama gibi büyük yetenekler çekirdeğe değil, `ai/` gibi ayrı servis olarak eklenir.

Ürün adı **Specta**'dır: arayüzde (sayfa başlığı, giriş ekranı, menü, üst bar) ve belgelerde bu ad kullanılır. Kodda kök ad
`Isdlc` olarak kalır (çözüm, namespace'ler, veritabanı, klasörler). "ISDLC" sürecin adıdır (Yazılım Geliştirme Yaşam
Döngüsü) ve süreçten söz eden metinlerde kalır.

## 2. Teknoloji yığını

| Katman | Teknoloji |
| --- | --- |
| Frontend | Angular, TypeScript |
| Backend | ASP.NET Core Web API (.NET) |
| Veritabanı | MSSQL (lokalde Docker ile) |
| Veri erişimi | Entity Framework Core, code-first migrations |
| Kod ve iş takibi | GitHub |
| Yapay zekâ ajanları | Python (FastAPI), ayrı servis (`ai/`); yalnızca backend çağırır, veritabanına erişmez |

Yığına yeni bir kütüphane veya paket eklenmeden önce geliştiriciye sorulur.

## 3. Planlanan modüller

Aşağıdaki liste kesin değildir; kapsam netleştikçe güncellenir.

**MVP'de yapılması planlananlar**

| Modül | Kod adı | Kısaca |
| --- | --- | --- |
| Giriş ve kullanıcı/rol yönetimi | `Identity` | Kullanıcı girişi, roller |
| Talepler ve projeler | `Projects` | Talep kaydı, proje listesi ve detayı |
| Süreç akışı | `Process` | 13 aşamalı ISDLC adımları, Evet/Hayır kararları, onaylar (Faz 8 · B8'de kalkar; yerini `WorkItems` alır) |
| Görevler (Faz 8) | `WorkItems` | Projede aşama ve görev, sorumlular, etiketler, bekleme bağlantıları, görev ekleri, proje şablonları (bkz. [docs/work-items.md](docs/work-items.md)) |
| Seviye ve uygunluk | `Assessment` | Seviye belirleme formu, müşteri uygunluk anketi (Faz 4 · B2) |
| Doküman takibi | `Documents` | Proje dokümanlarının durumu |
| Gereksinimler | `Requirements` | Gereksinim / User Story kayıtları |
| Risk yönetimi | `Risks` | Risk kaydı, olasılık × etki skoru |
| Açık konular | `OpenIssues` | Soru, aksiyon, karar, değişiklik talebi kayıtları |
| Toplantı tutanakları | `Meetings` | Tutanak, aksiyonların açık konulara aktarılması |
| Gösterge paneli | `Dashboard` | Özet göstergeler |
| Bildirimler | `Notifications` | Uygulama içi bildirimler |
| Denetim kaydı | `Audit` | Yapılan değişikliklerin kaydı |
| Süreç iyileştirme (Faz 4 · E5) | `ProcessImprovements` | İyileştirme önerisi, önceliklendirme, çalışma dokümanı, pilot değerlendirme |
| Genel arama (Faz 5 · F7) | `Search` | Üst bardaki arama: projeler, öneriler ve proje içi kayıtlar (yalnızca okur, tablo yok) |
| Yapay zekâ yardımcıları | `Agents` | Toplantı notlarından karar ve aksiyon önerisi (ekip onayıyla MVP'ye alındı); metinden risk, risk için puan ve önleyici aksiyon önerisi; e-postadan talep taslağı (Faz 5 · F6); ses kaydından tutanak notları (Faz 5 · F5) |

**Sonraki sürümlere bırakılanlar:** Test & UAT, Teklif & Maliyet, Kaynak Planlama, Faturalama,
Proje Devir, Otomasyon, toplantı ve risk yardımcıları dışındaki AI özellikleri (bkz. [docs/ai-vision.md](docs/ai-vision.md)).

## 4. Klasör yapısı

```
/
├─ AGENTS.md
├─ README.md
├─ docker-compose.yml
├─ .env.example
├─ backend/
│  ├─ Isdlc.sln
│  ├─ src/
│  │  ├─ Isdlc.Api/              # controller'lar, middleware, Program.cs
│  │  ├─ Isdlc.Application/      # servisler, DTO'lar, doğrulama, iş kuralları
│  │  ├─ Isdlc.Domain/           # entity'ler, enum'lar
│  │  └─ Isdlc.Infrastructure/   # DbContext, EF yapılandırmaları, migrations, seed
│  └─ tests/
│     └─ Isdlc.Application.Tests/
├─ ai/                         # yapay zekâ ajanları (Python): isdlc_ai/server.py HTTP servisi, prompt'lar, eval'ler
├─ frontend/
│  └─ src/app/
│     ├─ core/                   # kimlik doğrulama, interceptor, guard, sayfa düzeni
│     ├─ shared/                 # ortak bileşenler, pipe'lar
│     └─ features/<modul>/       # her modülün ekranları, servisleri, modelleri
└─ docs/
```

Backend'de her katmanın içinde modül klasörleri bulunur (`Isdlc.Application/Risks/` gibi).
Klasör adları Bölüm 3'teki kod adlarıdır.
Frontend'de `features/` altındaki klasörler aynı modüllerin kebab-case halidir (`open-issues`).

## 5. İsimlendirme kuralları

**Genel**
- Arayüzde görünen bütün metinler **Türkçe**.
- Kod, dosya, tablo, kolon, API yolu ve commit mesajları **İngilizce**.

**Backend (C#)**
| Öğe | Kural | Örnek |
| --- | --- | --- |
| Sınıf, metot, property | PascalCase | `RiskService`, `CalculateScore()` |
| Arayüz | `I` + PascalCase | `IRiskService` |
| Yerel değişken, parametre | camelCase | `projectId` |
| Private alan | `_` + camelCase | `_dbContext` |
| DTO | Amaç + `Dto` | `CreateRiskDto`, `RiskListItemDto` |
| Controller | Çoğul kaynak + `Controller` | `RisksController` |
| Entity | Tekil | `Risk`, `OpenIssue` |
| Enum ve değerleri | PascalCase | `ProjectStatus.Active` |

**Veritabanı**
| Öğe | Kural | Örnek |
| --- | --- | --- |
| Tablo | Çoğul, PascalCase | `Risks`, `OpenIssues` |
| Kolon | PascalCase | `ProjectId`, `CreatedAt` |
| Birincil anahtar | `Id` | `Id` |
| Yabancı anahtar | `<Entity>Id` | `ProjectId` |
| Kullanıcıya gösterilen kod | `Code` kolonu | `14` (Proje No), `RSK-001` |
| Migration | Ne yaptığını anlatan PascalCase | `AddRisksTable` |

**API**
- Yol: `/api/v1/<kaynak>`, kaynak çoğul ve kebab-case: `/api/v1/open-issues`
- Alt kaynak: `/api/v1/projects/{id}/risks`
- Ayrıntılı kurallar için Bölüm 7.

**Frontend (Angular)**
| Öğe | Kural | Örnek |
| --- | --- | --- |
| Dosya adı | kebab-case + tür | `risk-list.component.ts`, `risk.service.ts` |
| Sınıf | PascalCase + tür | `RiskListComponent`, `RiskService` |
| Model (interface) | PascalCase, tür eki yok | `Risk`, `OpenIssue` |
| Değişken, metot | camelCase | `loadRisks()` |
| Bileşen seçici | `app-` + kebab-case | `app-risk-list` |

**Git**
- Dal: `feature/kisa-ad`, `fix/kisa-ad` (ör. `feature/login-page`). GitHub Issue açılmaz.
- Commit: Conventional Commits, kapsam modül adı: `feat(risks): add risk score calculation`
- `main` dalına doğrudan push yapılmaz; değişiklikler PR ile gelir.
- PR, CI (`.github/workflows/ci.yml`) yeşil olmadan birleştirilmez. CI şunları kontrol eder:
  - **Backend:** derleme (uyarılar hata sayılır), testler, entity değişikliği için migration üretilmiş mi
  - **Frontend:** derleme, testler
  - **AI service:** Python testleri (gerçek model çağrılmaz)
- PR açmadan önce aynı kontroller lokalde çalıştırılabilir:
  - `dotnet build backend/Isdlc.sln -warnaserror` ve `dotnet test backend/Isdlc.sln` (Docker açık olmalı; bkz. Bölüm 9)
  - `dotnet ef migrations has-pending-model-changes --project backend/src/Isdlc.Infrastructure --startup-project backend/src/Isdlc.Api`
  - `frontend` klasöründe: `npm run build` ve `npx ng test --watch=false`
  - `ai` klasöründe: `.venv/Scripts/python -m pytest` (kurulum: [ai/README.md](ai/README.md))

## 6. Alan sözlüğü

Aynı kavram için herkesin aynı ismi kullanması amacıyla:

| Türkçe | Kodda |
| --- | --- |
| Talep / Proje | `Project` |
| Proje özeti (açık konu, risk, gereksinim, doküman sayıları ve ekip iş yükü; saklanmaz, hesaplanır) | `ProjectSummaryDto` (`GET /projects/{id}/summary`, Faz 5 · F1) |
| Ekip iş yükü (kişi başına açık konu ve bekleyen adım; saklanmaz, hesaplanır) | `TeamMemberWorkloadDto`, `ITeamWorkloadService` (Faz 5 · F2; F9 da kullanır) |
| Proje No | `Project.Code` (düz sıra numarası, metin olarak: `"14"`) |
| Talep sahibi (firma / birim) | `Project.CustomerName` |
| Talebi ileten kişi / iletişim bilgisi | `Requester` (`Project.RequesterName`, `Project.RequesterContact`; sistem kullanıcısı değildir) |
| Talep tarihi / talebi kayda alan | `Project.RequestDate` / `Project.CreatedById` |
| Talep notları | `Project.Notes` |
| Talep kaynağı / kanalı / türü | `RequestSource` (`Internal`, `External`, `Affiliated`), `RequestChannel` (`Email`, `Phone`, `Meeting`, `Other` + `Project.RequestChannelOther`), `RequestType` |
| Proje durumu | `ProjectStatus` (`Active`, `Closed`, `Rejected`, `Lost`, `Redirected`, `Postponed` = Ertelendi) |
| Talep Ret / Erteleme Formu (karar, karar tarihi, kararı veren, gerekçe kategorileri, açıklama, yeniden değerlendirme tarihi) | `RequestDecision` (`RequestDecisionKind`: `Reject`, `Postpone`; `DecisionReason`; `DecidedBy`, `ReevaluationDate`) |
| Öncelik | `ProjectPriority` |
| Kullanıcı | `User` |
| Uzmanlık alanları / "benimle nasıl çalışılır" notu | `User.Expertise` (virgülle ayrılmış metin), `User.WorkingNote` (Faz 5 · F9) |
| Kişi profili / sorumlu önerisi | `UserProfileDto` (`GET /users/{id}/profile`), `UserWorkloadDto` (`GET /users/workload`); sayılar `ITeamWorkloadService`'ten (bkz. [docs/users-api.md](docs/users-api.md)) |
| Şirket (uygulamayı kullanan kurum) / şirket kimliği | `Tenant` (`Code`, `Name`, `IsActive`; Faz 6) / `TenantId` (`Tenants` dışında her tabloda) |
| Şirkete ait kayıt / isteğin şirketi | `ITenantOwned` / `ITenantContext` (bkz. [docs/multi-tenancy.md](docs/multi-tenancy.md)) |
| Platform Yöneticisi / Şirket Yöneticisi | `User.IsPlatformAdmin` (şirketi ve yetkisi yok, `TenantId` boş) / `User.IsTenantAdmin` (yetki değil işaret); `ICurrentUserService.IsPlatformAdmin`, `IsTenantAdmin` |
| Geçici parola / parola değiştirme | `User.MustChangePassword`; `POST /auth/change-password` (`ChangePasswordDto`, en az 12 karakter, `PasswordRules`) |
| Şirket içi kullanıcı yönetimi / şirket yönetimi | `IUserAdminService` (`/users/manage`, `POST`/`PUT /users`, `reset-password`; yalnızca Şirket Yöneticisi) / `ITenantService` (`/tenants`; yalnızca Platform Yöneticisi, `GET /tenants/current` herkes) |
| Şablondan gelen kayıt (akış, doküman türü, soru seti) | `TemplateCode` (kopyalandığı `Seed/` kodu), `IsCustomized` (şirket değiştirdi mi) |
| Yetki / kullanıcının yetkileri (Faz 7, A2; unvanın yerini aldı) | `Permission` (`Analysis`, `ProjectManagement`, `Approval`, `Sales`, `Development`, `Testing`; adları `PermissionNames.ToDisplayName()`) / `UserPermission` (kullanıcı başına sıfır ya da daha fazla). Yalnızca akış işleri için istenir; akış dışındaki işler (risk, açık konu, tutanak, gereksinim, doküman, formlar, panel, arama, yapay zekâ) yetki istemez (bkz. [docs/configurability.md](docs/configurability.md)) |
| Adımın sorumlusu / onaylayanı | `ProcessStep.ResponsiblePermission` / `ApproverPermission` (yalnızca onay adımında) |
| Hazır yetki seti / eksik yetki mesajı | `PermissionPresets` (bugünkü unvanlar; kaydedilmez) / `PermissionMessages` (yetkinin adı ve şirket yöneticilerinin adları; ekran ve 403 aynı metni kullanır) |
| Adım ön koşulu (Faz 7, A4) | `ProcessStep.Prerequisites` (`RequestFormComplete`, `QuestionnaireComplete`, `LevelApplied`, `MeetingExists`, `RiskExists`, `RequirementsApproved`, `DocumentApproved`) |
| Atlama kuralı (Faz 7, A5) | `ProcessStep.Conditions` (`StepConditionRule`: `field`, `op`, `value`, `whenEmpty`); değerlendirme `StepConditions`. Faz 4'teki `RequiresExternalRequest`, `RequiresOffer`, `MinLevel` migration ile kurala çevrildi |
| Şirkete özel alan (Faz 7, A6) | `CustomField` / değeri `Project.CustomValues` |
| Akışın kullanımı (Faz 7, A7) | `ProcessFlow.UsedFor` (`NewRequest`, `AdditionalModule`, `Improvement`, `ResourcePlanning`, `Billing`); `ProcessFlowCodes`'un yerini alır |
| Yapay zekâ kullanım kaydı (Faz 7, A9) | `AiUsage`; şirketin modeli `Tenant.AiModel` |
| Ek geliştirme (devam eden projeye ek modül / geliştirme) ve ait olduğu proje | `Project` (`RequestType.AdditionalModule`, `Project.ParentProjectId`; kodu `14 / EG-01`) |
| İş akışı (yeni yazılım projesi, ek geliştirme, süreç iyileştirme, kaynak planlama, faturalama) | `ProcessFlow` (`Project.ProcessFlowId`; türü `ProcessFlowKind`: `Request`, `Improvement`, `ResourcePlanning`, `Billing`) |
| Aşama (akıştaki "bölüm") | `ProcessStage` |
| Adım | `ProcessStep` |
| Atlanan adım (yalnızca dış talepte / teklif hazırlanacaksa / seviye ≥ N) | Adımın atlama kuralları sağlanmıyor (`ProcessStep.Conditions`, yukarıda) |
| Teklif hazırlanacak mı | `Project.RequiresOffer` |
| "Hayır" cevabında dönülecek adım | `ProcessStepJump` |
| Adımda yapılan işlem | `StepRecord` |
| İşlem türü (Tamamlandı, Evet, Hayır, Reddedildi, Ertelendi, Değerlendirmeye geri alındı) | `StepAction` (`Postponed`, `Resumed` dahil) |
| Oluşturan / güncelleyen bilgisi | `AuditableEntity` (`CreatedAt`, `CreatedById`, `UpdatedAt`, `UpdatedById`) |
| Seviye | `Level` (`Project.Level`, 1–3; yalnızca `Assessment` uygular) |
| Seviye belirleme formu / sonucu | Soru seti `level` (`Questionnaire`); `LevelResultDto` (doküman seviyesi 1–3 ve araştırma süresi; saklanmaz, hesaplanır). Uygulanınca `Project.Level`, `Project.ResearchDays` |
| Müşteri uygunluk anketi / sonucu | Soru seti `customer-fit` (yalnızca dış talep); `CustomerFitRating` (`Fit`, `ConditionallyFit`, `Risky`, `NotFit`; saklanmaz, hesaplanır) |
| Formun eşikleri | `QuestionSet.Bands` (seed dosyasındaki `bands`), `ScoreBands`; eşikler koda yazılmaz |
| Doküman durumu | `DocumentStatus` (`NotStarted`, `InProgress`, `InReview`, `Approved`, `NotRequired`) |
| Doküman türü (takip edilen doküman) / projedeki dokümanı | `DocumentType` / `ProjectDocument` |
| Gereksinim (User Story dahil) | `Requirement` |
| Gereksinim türü / önceliği / durumu | `RequirementType` (`Business`, `Functional`, `NonFunctional`), `RequirementPriority` (`MustHave`, `ShouldHave`, `CouldHave`, `WontHave`), `RequirementStatus` (`Draft`, `InReview`, `Approved`, `Cancelled`) |
| Kabul ölçütleri | `AcceptanceCriteria` |
| Risk | `Risk` (`Probability`, `Impact`, `Score`; skor saklanmaz, hesaplanır) |
| Risk kategorisi / durumu / seviyesi | `RiskCategory`, `RiskStatus` (`Open`, `Monitoring`, `Closed`), `RiskSeverity` (`Low`, `Medium`, `High`) |
| Önleyici aksiyon | `Risk.Mitigation` |
| Talep Sahibi ile paylaşılır | `Risk.IsSharedWithRequester` |
| Açık konu | `OpenIssue` |
| Açık konu türü / durumu | `OpenIssueType` (`Question`, `Action`, `Decision`, `ChangeRequest`, `Dependency`, `Assumption`), `OpenIssueStatus` (`Open`, `InProgress`, `Closed`) |
| Sorumlu (açık konu) | `OwnerUserId` (ekip üyesi) ya da `OwnerName` (sistem dışı kişi) |
| Termin | `DueDate` |
| Toplantı tutanağı | `Meeting` |
| Toplantı türü | `MeetingType` |
| Katılımcılar / gündem | `Participants`, `Agenda` (Faz 4 · E4: katılımcılar ad + rol satırları, `MeetingParticipant`) |
| Ziyaret tutanağı | Türü `MeetingType.CustomerVisit` olan `Meeting` (`ReturnDate`, `PlannedActivities`, `CompletedActivities`) |
| Tutanağı yazan / toplantı özeti / sonraki adımlar | `Meeting.RecordedById`, `Summary`, `NextSteps` |
| Tamamlanan / devam eden aşamalar (tutanakta) | `Meeting.CompletedStages`, `OngoingStages` |
| Tutanaktan aktarılan kayıt | `OpenIssue.SourceMeetingId` |
| Talep Analizi'nden aktarılan kayıt / görüşme yöntemi | `OpenIssue.SourceQuestionAnswerId` / `Questionnaire.Method` |
| Bildirim | `Notification` (alıcı başına bir satır; `ReadAt` okunma zamanı). Modüller yalnızca `INotificationService` ile gönderir |
| Denetim kaydı | `AuditLog` |
| Soru bankası: soru seti / soru / seçenek | `QuestionSet` (`level`, `request-analysis`, `risk-analysis`, `internal-approval`) / `Question` / `QuestionOption` |
| İş tipi / alt kategori (soru listesi seçimi) | `WorkType` (akış anahtarı, ör. `new-software-project`) / `Subcategory` (= `RequestSource`) |
| Projede doldurulan form / cevap | `Questionnaire` / `QuestionAnswer` |
| Zorunlu / duruma bağlı soru | `QuestionRequirement` (`Required`, `Conditional`) |
| Seçeneğin anlamı | `OptionMeaning` (`Complete`, `Partial`, `Open`, `Negative`, `NotApplicable`) |
| Süreç iyileştirme önerisi | `process-improvement` akışındaki `Project` kaydı (kod `SI-001`) + 1'e 1 `ProcessImprovement` (modül `ProcessImprovements`) |
| Önerinin kaynağı / önceliği | `ImprovementSource` (`Retrospective`, `DefectOrComplaint`, `EmployeeSuggestion`, `ManagementGoal`), `ImprovementPriority` (`High`, `Medium`, `Low`; saklanmaz, etki + sıklık + kolaylıktan hesaplanır) |
| Etkilediği süreç / öneriyi getiren | `ProcessImprovement.AffectedProcess`, `SuggestedBy` |
| Çalışma dokümanı (mevcut durum, kök neden, çözüm, pilot planı, fayda / maliyet) | `CurrentState`, `RootCause`, `Solution`, `PilotPlan`, `CostBenefit` |
| Pilot hedefi / gerçekleşen / sonuç | `PilotTarget`, `PilotActual`, `PilotResult` (`Met`, `PartiallyMet`, `NotMet`) |
| Genel arama / sonuç grubu | `ISearchService` (`GET /search?q=`), `SearchResultDto` / `SearchGroupDto<T>` (her türden en fazla 5 satır ve toplam; bkz. [docs/search-api.md](docs/search-api.md)) |
| Kayıt bağlantısı ("Bağlantıyı kopyala") | `RecordLink` (`shared/models/record-link.ts`), `app-copy-link-button`; proje içi kayıt `/projects/{id}?tab=risks&id=12` (bkz. [docs/record-links.md](docs/record-links.md)) |
| Görev / aşama (Faz 8) | `WorkItem` (kodu `GRV-001`) / `Milestone`; modül `WorkItems` (bkz. [docs/work-items.md](docs/work-items.md)) |
| Görevin durumu / kategorisi | `WorkItemStatus` (`Backlog` Bekleyen, `Todo` Yapılacak, `InProgress` Devam Ediyor, `InReview` İncelemede, `Done` Tamamlandı, `Canceled` İptal Edildi, `Duplicate` Mükerrer; sabit) / `WorkItemStatusCategory` (saklanmaz); kurallar `WorkItemRules` |
| Görevin önceliği | `WorkItemPriority` (`None`, `Urgent`, `High`, `Medium`, `Low`) |
| Görevin sorumluları / etiketi | `WorkItemAssignee` (görev başına sıfır ya da daha fazla) / `Label` (şirketin tanımladığı), `WorkItemLabel` |
| Bekleme bağlantısı ("bu görev şunu bekler") | `WorkItemDependency` (`WorkItemId`, `WaitsForId`) |
| Onay gerekir | `WorkItem.RequiresApproval` |
| Görev eki (belge) / dosya depolama | `Attachment` / `IFileStorage`, `LocalFileStorage` |
| Proje şablonu | `ProjectTemplate` (`Content`: aşamalar, görevler, bağlantılar; JSON) |
| Projenin türü (Faz 8) | `ProjectKind` (`Request`, `Improvement`); `ProcessFlow.UsedFor`'un yerini alır |
| Yapay zekâ yardımcısı / önerisi | `Agents` modülü; tutanak önerileri `MeetingSuggestionsDto`, risk önerileri `RiskSuggestionsDto` ve `RiskAssessmentSuggestionDto`, e-postadan talep taslağı `RequestDraftDto`, ses kaydının metni `MeetingTranscriptDto` (kaydedilmez, formu doldurur) |

Yeni bir kavram gerektiğinde önce bu tabloya eklenir.

## 7. Ortak API kuralları

Backend iskeletinde uygulanmıştır; yeni kod bu yapıları kullanır.

| Konu | Kural | Backend'de nerede |
| --- | --- | --- |
| Yol | Controller'lar `ApiControllerBase`'den türer. Yol, controller adından otomatik üretilir: `OpenIssuesController` → `/api/v1/open-issues` | `Isdlc.Api/Common/ApiControllerBase.cs` |
| Hatalar | Her hata `ProblemDetails` biçiminde döner (`title`, `status`, `detail`, `traceId`) | `Isdlc.Api/Common/GlobalExceptionHandler.cs` |
| Kayıt yok | Servis `NotFoundException` fırlatır → 404 | `Isdlc.Application/Common/Exceptions/` |
| İş kuralı ihlali | Servis `BusinessRuleException` fırlatır → 400. Mesaj kullanıcıya gösterilir, Türkçe yazılır | `Isdlc.Application/Common/Exceptions/` |
| Alan hatası (serviste) | DTO özniteliğinin bilemediği alan kuralı (ör. şirkete özel alanlar) için servis `FieldValidationException` fırlatır → 400, otomatik doğrulama hatalarıyla aynı biçim (`errors: { "customValues.bolge": [...] }`) | `Isdlc.Application/Common/Exceptions/` |
| Yetki yok | Servis `ForbiddenException` fırlatır → 403 | `Isdlc.Application/Common/Exceptions/` |
| Servis kullanılamıyor | Bağlı olunan servis (ör. yapay zekâ servisi) kapalıysa `ServiceUnavailableException` → 503. Mesaj Türkçe | `Isdlc.Application/Common/Exceptions/` |
| Çakışma | Servis `ConflictException` fırlatır → 409. `RowVersion` uyuşmazlığı (`DbUpdateConcurrencyException`) da otomatik 409 olur | `Isdlc.Application/Common/Exceptions/` |
| Beklenmeyen hata | 500 ve genel bir mesaj döner; ayrıntı yalnızca loga yazılır | `GlobalExceptionHandler` |
| Enum | JSON'da metin olarak gönderilir: `"Active"` | `Program.cs` |
| Tarih | `DateTime` UTC tutulur, ISO 8601 ve `Z` ekiyle gönderilir: `2026-11-04T12:00:00Z`. Veritabanından okunan tarihler otomatik UTC işaretlenir | `Persistence/Converters/UtcDateTimeConverter.cs` |
| Sayfalama (istek) | Liste uç noktaları `?page=1&pageSize=20` alır: `List([FromQuery] PageRequest pageRequest)`. Sayfa boyutu en fazla 100. **Parametreye `page` adını verme**, değerler okunmaz. Serviste sıralanmış sorguya `.ApplyPaging(pageRequest)` uygulanır | `Isdlc.Application/Common/Models/PageRequest.cs`, `PagingExtensions.cs` |
| Sayfalama (cevap) | Liste uç noktaları `PagedResult<T>` döner: `{ "items": [...], "totalCount": 42 }` | `Isdlc.Application/Common/Models/PagedResult.cs` |
| JSON alan adları | camelCase (`totalCount`, `projectId`) | ASP.NET Core varsayılanı |

Controller'lar `try/catch` yazmaz; hatayı servis fırlatır, `GlobalExceptionHandler` çevirir.

**Doğrulama hataları (400)** DTO'daki özniteliklerden (`[Required]`, `[MaxLength]`, `[Range]` vb.) otomatik üretilir
(`Isdlc.Api/Common/ValidationConfiguration.cs`):

```json
{ "title": "Girilen bilgiler geçersiz.", "status": 400,
  "errors": { "expectedStepId": ["Mevcut adım belirtilmelidir."], "note": ["En fazla 1000 karakter olabilir."] } }
```

- `errors` anahtarları JSON alan adıdır (camelCase); frontend hatayı aynı adlı form alanının altında gösterir.
  Okunamayan bir istek gövdesi (bozuk JSON) boş anahtarla (`""`) döner.
- Özniteliğe yazılan `ErrorMessage` kullanılır. Yazılmamışsa Türkçe varsayılan mesaj çıkar ("Bu alan zorunludur.",
  "En fazla 1000 karakter olabilir."). Alana özel bir açıklama gerekiyorsa `ErrorMessage` Türkçe yazılır.

## 8. Veritabanı kuralları

Veri modeli: [docs/data-model.md](docs/data-model.md).

- **Entity yeri:** `Isdlc.Domain/<Modul>/`. EF ayarları `Isdlc.Infrastructure/<Modul>/<Entity>Configuration.cs`
  (`IEntityTypeConfiguration<T>`); DbContext bu sınıfları kendiliğinden bulur. Yeni entity için `IsdlcDbContext`'e bir `DbSet` eklenir.
- **Veri erişimi:** Application servisleri veritabanına `IApplicationDbContext` üzerinden erişir
  (`Isdlc.Application/Common/Interfaces/`); `IsdlcDbContext`'i doğrudan kullanmaz. Yeni entity'nin `DbSet`'i
  hem `IsdlcDbContext`'e hem `IApplicationDbContext`'e eklenir. Yalnızca okuyan sorgular `AsNoTracking()` ile
  yazılır ve `Select` ile doğrudan DTO'ya çevrilir.
- **Servis kaydı:** Her modül kendi servisini `Isdlc.Application/DependencyInjection.cs` içindeki `AddApplication()`'a ekler.
- **Metin kolonları** her zaman `HasMaxLength` ile sınırlanır.
- **Enum'lar** veritabanında metin olarak tutulur (`"Active"`); ayrıca ayar gerekmez.
- **Kayıt silinmez.** Bütün ilişkiler `Restrict`'tir; kullanıcı pasife alınır, süreç geçmişi korunur.
- **Şirketler (çok şirketli yapı, Faz 6):** Kurallar [docs/multi-tenancy.md](docs/multi-tenancy.md)'de.
  - Her yeni entity `ITenantOwned` uygular (`int TenantId`). `User` istisnadır (`TenantId` boş olabilir).
  - `TenantId`'yi kaydederken `TenantInterceptor` doldurur; kodda elle atanmaz. Başka şirketin kaydı ya da şirketsiz kayıt
    kaydedilemez (500, loga yazılır).
  - Okurken global sorgu filtresi yalnızca isteğin şirketini (`ITenantContext`) gösterir; servisler ayrıca filtre yazmaz.
    Sayaçlar ("en büyük + 1") da kendiliğinden şirket içinde sayar.
  - `IgnoreQueryFilters()` yalnızca sözleşmenin Bölüm 3'teki yerlerinde, üstünde `// tenant: <neden>` yorumuyla kullanılır.
  - Kodla aranan benzersizlikler şirkete göredir: `(TenantId, Code)` / `(TenantId, Key)`.
  - Uygulama kodunda ham SQL (`FromSql`, `ExecuteSql`) yok; filtreyi atlar. Yalnızca migration'larda.
  - İstekten gelen id (sorumlu, analist, ana proje…) yabancı anahtara okunmadan yazılmaz; okumak filtreden geçirir.
  - Kullanıcısız çalışan kod (seed) işe başlamadan şirketi ayarlar: `ITenantContext.Use(tenantId)`.
- **Denetim alanları:** İşlem verisi tutan entity'ler `AuditableEntity`'den türer ve yapılandırmada `builder.ConfigureAuditFields()`
  çağrılır. Alanları `AuditableEntityInterceptor` kaydederken doldurur; kodda elle atanmaz.
- **Denetim kaydı (`AuditLog`):** Proje verisi tutan entity'ler `IAudited` arayüzünü taşır; projeye ait kayıtlar
  (Risk, Requirement vb.) ayrıca `IProjectRecord` taşır. Bu entity'lerdeki her değişiklik, alan bazında eski/yeni
  değerleriyle `AuditLogs` tablosuna otomatik yazılır (`AuditLogInterceptor`). Seed tabloları, `StepRecord` ve `User` loglanmaz.
- **Giriş yapan kullanıcı:** `ICurrentUserService.UserId` ve şirketi `ICurrentUserService.TenantId`. API'de JWT'nin
  `sub` ve `tenant` claim'lerinden okunur (`HttpCurrentUserService`). Faz 6'dan önce alınmış token'da `tenant` yoktur;
  o kullanıcı yeniden giriş yapana kadar hiçbir kayıt görmez. Giriş: `POST /api/v1/auth/login` (`{ email, password }`), cevap
  `{ token, expiresAt, user, mustChangePassword }` (`user`: `tenant { id, code, name }`, `isTenantAdmin`, `isPlatformAdmin` ve
  `permissions` dahil); `GET /users/me` aynı `user`'ı döner.
  hatalı giriş, pasif kullanıcı, pasif şirket ve bilinmeyen e-posta aynı 401'i alır.
  Her istekte kullanıcının ve şirketinin aktifliği kontrol edilir (1 dakika önbellekli, `AccountGateMiddleware`); biri pasifse
  401. Geçici parolayla giren kullanıcı `POST /auth/change-password` dışındaki her istekte 403 alır.
  **Yetkiler token'a yazılmaz:** servis gerekince veritabanından okur (`IApplicationDbContext.LoadAccessAsync`,
  `IsActiveUserWithAsync`; `Isdlc.Application/Identity/UserAccess.cs`), böylece Şirket Yöneticisinin değişikliği bir sonraki istekte
  geçerlidir. Eksik yetkide `ForbiddenException(PermissionMessages…)`: hangi yetkinin gerektiği ve şirket yöneticilerinin adları.
  Girişsiz hiçbir uç nokta çalışmaz (`[AllowAnonymous]` olanlar hariç). Swagger'da token'ı "Authorize"
  düğmesine yapıştırın. Lokal test parolası ve JWT anahtarı `dotnet user-secrets` ile verilir
  (`Identity:TestPassword`, `Jwt:SigningKey`; bkz. README); repoya yazılmaz. Servis testlerinde kullanıcı
  `TestUser` ile verilir (Bölüm 9).
- **Bildirimler:** Modüller bildirimi yalnızca `INotificationService` ile gönderir (`Isdlc.Application/Notifications/`).
  `NotificationService` bildirimi alıcıya yazar (zil ve `/notifications`); kimse kendi işlemi için bildirim almaz ve bildirim
  kaydedilemezse asıl işlem bozulmaz (bkz. [docs/notifications-api.md](docs/notifications-api.md)).
- **Yapay zekâ servisi:** Backend, `ai/` servisini `Agents:ServiceUrl` adresinden `Agents:ServiceKey` anahtarıyla çağırır
  (`Isdlc.Infrastructure/Agents/`). Adres boşsa ya da servis cevap vermiyorsa `GET /api/v1/agents/status` kapalı döner ve
  ekranlar yapay zekâ butonlarını göstermez. Ajan kayıt oluşturmaz; önerileri kişi inceleyip normal ekrandan kaydeder.
  Her şirketin iki anahtarı vardır (`Tenant.AiEnabled`, `AiDataSharingAllowed`): metni dış modele gönderen yardımcılar ikisini,
  ses kaydını metne çevirme yalnızca birincisini ister; kural `CompanyAiRules`, kapalıysa servis çağrılmadan 503
  ("Yapay zekâ yardımcıları şirketiniz için kapalı."). Anahtarları Şirket Yöneticisi `PUT /api/v1/tenants/current/settings` ile değiştirir.
  Faz 7 · A9: şirketin modeli (`Tenant.AiModel`, boşsa servisin varsayılanı) her istekte servise gönderilir; servis meşgulse
  kendi yedeklerini dener (`GEMINI_FALLBACK_MODELS`). Her çağrı, başarısızı da, `AiUsage`'a yazılır (`AgentService.TrackAsync`;
  kayıt yazılamazsa yalnızca loglanır). Aylık token sınırı (`Tenant.AiMonthlyTokenLimit`) dolduysa metin gönderen yardımcılar
  servis çağrılmadan 503 döner (`AiUsageRules`). Yeni bir yardımcı da `TrackAsync` ile çağrılır.
  Yalnızca sahte veriyle çalışılır (şirketin veri gönderme kararı bekleniyor).
- **Dosyalar (Faz 8 · B3):** Yüklenen dosyalar `IFileStorage` ile saklanır (bugün `LocalFileStorage`, klasör `Storage:RootPath`, boşsa
  `App_Data/files`; git dışında). Diskteki ad uygulamanın ürettiği anahtardır, kullanıcının dosya adı yola girmez. Dosya yalnızca API
  üzerinden, kayıt şirket filtresinden geçerek indirilir; kaldırılan ekin kaydı ve dosyası saklanır (bkz. [docs/work-items.md](docs/work-items.md) → 6).
- **Eşzamanlılık:** `Project.RowVersion` aynı kaydın aynı anda güncellenmesini yakalar ve 409 döner.
- **Seed:** `Isdlc.Infrastructure/Seed/` altındaki akış, doküman türü ve soru seti dosyaları **şablondur**. Uygulama her
  açılışta **her aktif şirket** için sırayla çalışır (`DatabaseInitializer`): şirketin henüz almadığı şablonları ona kopyalar,
  şirketin değiştirmediği kopyaları (`IsCustomized = false`) dosyayla eşitler; kopyalar `TemplateCode` ile eşleşir. Yeni şirket
  açılırken de aynı kod çalışır: `ITenantContext.Use(yeniŞirket)` ve `ITenantTemplates.ApplyAsync()` (çağıran transaction açar).
  `Seed/users.json` ve örnek projeler yalnızca Ithinka'nındır (örnek projeler yalnızca geliştirme ortamında).
  Metin, rol ve dönüş değişiklikleri için yalnızca dosya değiştirilir; şablona adım eklemek, çıkarmak veya sıralamak migration
  ister ve migration yalnızca şirketlerin değiştirmediği kopyaları değiştirmelidir (bkz. data-model.md → Seed verisi).
  Şirket kendi akışını ekrandan düzenler (Faz 7 · A7, `IProcessFlowEditService`); düzenlenen akış `IsCustomized` olur.
  Servisler akışı koduyla değil `ProcessFlow.UsedFor` ile bulur (`ProcessFlowQueries.FlowIdForAsync`); `ProcessFlowCodes`
  yalnızca şablon kodlarıdır. Akışın adımlarını yürüyen kod pasif adımları atlar (`ConditionalStepsAsync`).
- **Migration:** Geliştirme ortamında API açılırken otomatik uygulanır. Üretmek için (repo kökünde):
  `dotnet ef migrations add <Ad> --project backend/src/Isdlc.Infrastructure --startup-project backend/src/Isdlc.Api --output-dir Persistence/Migrations`

## 9. Backend testleri

- Testler `backend/tests/Isdlc.Application.Tests` içinde, test edilen modülün klasöründe durur (`Process/ProcessServiceTests.cs`).
- Çapraz test kuralı için: PLANNING.md → Birlikte çalışma kuralları.
- **Veritabanı kullanan testler** gerçek SQL Server ile çalışır (Testcontainers). Test sınıfına `[Collection("Database")]`
  yazılır ve kurucuda `DatabaseFixture` alınır. Servis, `database.CreateScope()` ile açılan kapsamdan alınır.
- Fixture test çalışması başına bir kez Docker'da SQL Server açar, gerçek migration'ları ve seed'i yükler
  (süreç akışı, kullanıcılar, örnek projeler). Bu yüzden `dotnet test` için **Docker açık olmalıdır**.
- Bütün testler aynı veritabanını paylaşır. Veri değiştiren bir test, başka testlerin kullandığı seed kayıtlarını
  değiştirmez; kendi kaydını oluşturup onunla çalışır.
- Ortak yardımcılar (`tests/Isdlc.Application.Tests/Common/`):
  - `TestProjects.CreateAsync(database)`: hiçbir adımda beklemeyen yeni, aktif bir proje (Faz 8). Akışa ihtiyacı olmayan
    yeni testler bunu kullanır; başka şirkette `TestProjects.CreateAsync(database, database.DenemeId)`.
  - `TestWorkItems`: görev (`CreateAsync`, kodu `GRV-001`'den sırayla), bekleme bağlantısı (`LinkAsync`), aşama
    (`CreateMilestoneAsync`) ve etiket (`CreateLabelAsync`, her seferinde benzersiz adla) doğrudan veritabanına yazılır.
  - `TestProjects.CreateAsync(database, "4.7")`: istenen adımda bekleyen yeni bir proje; seed kullanıcılarının e-postaları da burada.
    Başka şirkette: `TestProjects.CreateAsync(database, "5", tenantId: database.DenemeId)` (şirketin akış kopyası ve kullanıcıları).
    B8'de kalkar.
  - `TestUser`: servisi belirli bir kullanıcı giriş yapmış gibi kurmak için (`new ProcessService(db, new TestUser(id), ...)`).
    Şirketi Ithinka'dır; başka şirket için `new TestUser(id, tenantId)`.
  - **Şirket:** `database.CreateScope()` Ithinka olarak çalışır. Başka şirket için `database.CreateScope(tenantId)`:
    o kapsamdaki DbContext yalnızca o şirketi görür ve yeni kaydı ona yazar. Filtre `TestUser`'a değil kapsama bakar.
    Kapsam, kayıtları (oluşturan, güncelleyen, denetim kaydı) o şirketin ilk aktif kullanıcısı olarak kaydeder.
    `TestUsers.CreateAsync(…, tenantId: …)` başka şirkete kullanıcı açar. Şirketler arası ayrım testleri `Tenants/` altındadır.
  - **İkinci şirket:** fixture Ithinka'nın yanında **Deneme A.Ş.**'yi açar (`database.DenemeId`); açılış seed'i ona şablonları
    verir, kullanıcıları `TestTenants`'tadır (`TestTenants.DenemeAnalyst` vb.). Ayrıca seed'in atlaması gereken pasif bir şirket
    vardır (`database.InactiveTenantId`). Şablonları değiştiren testler kendi şirketini açar.
  - `RecordingNotificationService`: gönderilen bildirimleri listede tutar; test ne gönderildiğini kontrol eder.
  - **Adım ön koşulları (Faz 7 · A4):** bir adımı tamamlayan test, adımın ön koşulunu önce sağlar:
    `TestProjects.SatisfyAsync(database, projectId, PrerequisiteKind.MeetingExists)` (seviye, tutanak, risk).
- Saf kural sınıfları (`ProcessProgress`, `ProcessTransitions` gibi) veritabanısız test edilir; bütün kombinasyonlar burada denenir.
- Test adı neyi kontrol ettiğini söyler: `Metot_Durum_Beklenen` (ör. `GetStages_Returns13StagesInOrder`).
