# Projects Modülü — API Sözleşmesi

Talep kaydı, proje listesi ve proje detayı. Veri modeli: [data-model.md](data-model.md) → `Project`.
Durum: **onaylandı** (5 Kasım 2026). Faz 4 değişiklikleri (D1, aşağıda "Talep Kayıt Formu'na uyum"): **onaylandı ve uygulandı** (12 Kasım 2026). Sorumlu: Dide.
Faz 8: `requiresNda` (NDA alanı) kaldırıldı (karar 15e); şirket isterse talep formuna kendi alanı olarak ekler.

Bütün uç noktalar AGENTS.md'deki ortak kurallara uyar: `/api/v1/` öneki, enum'lar metin, tarihler UTC / ISO 8601
(`DateOnly` alanları `2026-11-05` biçiminde), hatalar `ProblemDetails`, listeler `items` + `totalCount`,
JSON alanları camelCase, doğrulama hataları `errors.<alanAdı>` altında Türkçe.

## Ekip kararları

| # | Soru | Karar |
| --- | --- | --- |
| 1 | Talebi kim açabilir, kim düzenleyebilir? | **Yalnızca İş Analisti** talep açar (diğer roller 403). Düzenleme: giriş yapmış her aktif kullanıcı |
| 2 | Kapanmış (aktif olmayan) projenin temel bilgileri düzenlenebilir mi? | Hayır, 409. Proje kayıtlarındaki kuralla aynı |
| 3 | Prototipteki "Talepler" ve "Projeler" menüleri ayrı mı kalacak? | Tek liste, `phase` filtresiyle: onay bekleyen talepler Talepler'de, geri kalan her şey (kabul edilmiş ve kapanmış) Projeler'de. Bir kayıt iki listede birden görünmez (aşağıda) |
| 4 | Liste sütunları ve filtreler yeterli mi? | Evet: aşağıdaki `ProjectListItemDto` ve filtreler |
| 5 | Formdaki kullanıcı listesi (`GET /users`) kimde? | Dide yazar (`Identity` modülünün klasöründe); Baran onayladı |

## Erva ile alınan kararlar

- Yeni talep **`Active`** durumda ve akışın **ilk adımında** (yeni yazılım projesi akışında 1: "Talep alınır ve Proje No
  verilir") oluşturulur. İlk adımın metni talep kaydının kendisidir; adımı tamamlamak `Process`'in işidir.
- `Status`, `CurrentStepId` ve `Priority` alanlarını **yalnızca `Process`** değiştirir; `Level`'i **yalnızca `Assessment`**.
  `Projects`'in hiçbir uç noktası bu dört alanı almaz ve değiştirmez.

## Talep Kayıt Formu'na uyum (Faz 4, D1)

Kaynak: şirketin Talep Kayıt Formu (ISDLC-Form-Analiz-002, v2.0) ve Proje Kayıt Listesi (ISDLC-Form-PM-032).
Kararlar: [phase-4-plan.md](phase-4-plan.md) → Alınan kararlar.

**Formdaki alanlar ve API karşılıkları:**

| Formdaki alan | API alanı | Değişiklik |
| --- | --- | --- |
| Proje No | `code` | `"ISDLC-2026-014"` yerine düz sayı: `"14"` (aşağıda "Proje No") |
| Proje Adı | `name` | — |
| Talep Tarihi | `requestDate` | `startDate` bu adı alır (aşağıda) |
| Talep Sahibi (Firma / Birim) | `customerName` | Yalnızca ekrandaki etiket değişir |
| Talebi İleten Kişi | `requesterName` | Yalnızca ekrandaki etiket değişir |
| İletişim (E-posta / Telefon) | `requesterContact` | **Yeni**, isteğe bağlı |
| Talebi Kayıt Altına Alan Kişi | `createdBy` | Yeni alan yok: talebi sisteme giren İş Analisti zaten tutuluyor |
| Talep Açıklaması | `description` | — |
| Talep Kanalı | `requestChannel`, `requestChannelOther` | `Written` / `Verbal` yerine formdaki dört seçenek: `Email`, `Phone`, `Meeting` (Toplantı), `Other` (Diğer). "Diğer" seçilince ne olduğu `requestChannelOther`'a yazılır |
| Talep Kaynağı | `source` | Formda iki seçenek: `Internal` (Kurum İçi Talepler), `External` (Dış Talepler (Müşteri)). `Affiliated` (İlişkili şirket) soru bankasının üçüncü alt kategorisi olarak API'de kalır, talep formunda sunulmaz |
| Notlar | `notes` | **Yeni**, isteğe bağlı |
| Teklif hazırlanacak mı (akış) | `requiresOffer` | **Yeni** API alanı (entity'de E1'den beri var); zorunlu |

Formda olmayan `requestType`, `businessAnalystId`, `projectManagerId` ve `dueDate` aynen kalır.

**Kararlar:**

| # | Konu | Karar |
| --- | --- | --- |
| D1-1 | `startDate` ne olacak? | **`requestDate` (Talep tarihi)** olur. Kayıt bir talep olarak açıldığı için "başlangıç" o talebin tarihidir; projenin başlama tarihi akıştaki "proje başlatma" adımıyla gelir. Kolon yeniden adlandırılır, veri korunur |
| D1-2 | Talebi kayda alan kişi ayrı alan mı? | Hayır. Talebi yalnızca İş Analisti açar (karar 1); kaydı açan kişi `createdBy` olarak zaten tutuluyor ve detayda "Talebi kayda alan" etiketiyle gösterilir |
| D1-3 | Talep kaynağı ve teklif bilgisi sonradan değiştirilebilir mi? | Yalnızca kayıt, akışın bu iki bilgiye bağlı **ilk adımına gelmeden** (yeni yazılım projesinde 4. adım). Sonrasında 409: hangi adımların atlandığı bu iki bilgiyle belirlendiği için geçmiş tutarsız olur. Aynı değeri tekrar göndermek hata değildir |
| D1-4 | Mevcut kayıtlar | Migration çevirir: kod `ISDLC-2026-014` → `14`, kanal `Written` → `Email`, `Verbal` → `Phone` |
| D1-5 | Form düzeni | Talep formu ve proje detayı, Talep Kayıt Formu'nun alanlarını **aynı sırada ve aynı adlarla** gösterir. Formda olmayan alanlar (teklif, talep türü, sorumlular, bitiş tarihi) **yeni talep formunda gösterilmez**; düzenleme ekranında ve detayda ayrı bir "Süreç Bilgileri" bölümündedir. Yeni talepte ekran şunları gönderir: talep türü `NewProject`, teklif `true` (hiçbir adım atlanmaz; "teklif yok" 4. adıma kadar düzenlemede seçilir), iş analisti talebi açan İş Analisti, diğerleri boş. API kuralları değişmez. Kanal kararı (phase-4-plan.md) belgeye göre güncellendi: dört seçenek |

## Ek geliştirme (Faz 4, D3)

Kaynak: ek geliştirme akışının 1. adımı — "Talep alınır ve projeyle ilişkilendirilir. Proje Kayıt Listesi'nden talebin
ait olduğu proje bulunur." Talep, yeni projeyle **aynı formdan** girer; fark, hangi projeye ait olduğunun seçilmesidir.

| # | Konu | Karar |
| --- | --- | --- |
| D3-1 | Nereden açılır? | Talepler → Yeni talep. Formun başında "Talep neyle ilgili?": **Yeni yazılım projesi** / **Mevcut projeye ek geliştirme**. Ek geliştirmede "İlgili proje" seçilir. Projenin "Ek Geliştirmeler" sekmesindeki "Yeni ek geliştirme" düğmesi aynı formu o proje seçili açar (`/requests/new?parentProjectId=14`) |
| D3-2 | Ne kaydedilir? | Ana projeye bağlı **ayrı bir kayıt** (`Project.ParentProjectId`), `add-on` akışının ilk adımında. Kendi süreci, seviyesi, riskleri, dokümanları ve sekmeleri olur. Talep türü `AdditionalModule` (ekranda "Ek geliştirme") |
| D3-3 | Numarası | Ana projenin Proje No'su + proje içinde sıra: `14 / EG-01`, `14 / EG-02`. Yeni Proje No almaz; Proje No sırasını etkilemez. Sıra 99'dan sonra büyümeye devam eder (`EG-100`) |
| D3-4 | Hangi projeye açılabilir? | Yalnızca **yeni yazılım projesine**, ve proje **kabul edilmişse** (aktif ve proje bölümünde, yani Projeler'de) ya da **tamamlanmışsa** (`Closed`). Talep aşamasındaki, reddedilmiş, kaybedilmiş, yönlendirilmiş bir kayda ve bir ek geliştirmenin kendisine açılamaz (400) |
| D3-5 | Sonradan değişir mi? | Hayır. Yeni proje ek geliştirmeye, ek geliştirme yeni projeye çevrilemez; ait olduğu proje değiştirilemez (400) |
| D3-6 | Nerede görünür? | Talepler / Projeler listesinde ana projesinin hemen önünde (`14 / EG-02`, `14 / EG-01`, `14`); ana projenin "Ek Geliştirmeler" sekmesinde; Proje No ile arama ana projeyi ve ek geliştirmelerini bulur. Ek geliştirme akışının proje bölümü olmadığı için aktif ek geliştirme Talepler'de, kapanmışı Projeler'de durur |


- **Okuma:** giriş yapmış her kullanıcı.
- **Talep açma:** yalnızca aktif bir **İş Analisti** (karar 1). Diğer roller 403 alır.
- **Güncelleme:** giriş yapmış her aktif kullanıcı (karar 1), yalnızca aktif projede (karar 2).
  Talep kaynağı ve teklif bilgisi akıştaki ilk koşullu adıma kadar (karar D1-3).
- **Silme yok.** Yanlış açılmış talebi Yazılım Departman Yöneticisi `Process` üzerinden reddeder (`POST .../process/reject`).
- **Eş zamanlı düzenleme:** İstemci `rowVersion` göndermez; temel bilgilerde son kaydeden kazanır, her değişiklik
  denetim kaydında görünür (proje kayıtlarıyla aynı kural). `Project.RowVersion` aynı anda yapılan iki kaydı
  yakalamaya devam eder (409).

## Uç noktalar

| İstek | Açıklama | Başarılı cevap |
| --- | --- | --- |
| `GET /projects` | Proje listesi (filtreli, sayfalı) | `200` `PagedResult<ProjectListItemDto>` |
| `GET /projects/{projectId}` | Proje detayı | `200` `ProjectDto` |
| `GET /projects/{projectId}/summary` | Proje özeti (Faz 5 · F1; aşağıda) | `200` `ProjectSummaryDto` |
| `POST /projects` | Yeni talep | `201` `ProjectDto` (`Location: /api/v1/projects/{id}`) |
| `PUT /projects/{projectId}` | Temel bilgileri güncelle | `200` `ProjectDto` |
| `GET /users` | Formdaki kişi seçimi için kullanıcı listesi (karar 5) | `200` `UserLookupDto[]` |

**Liste filtreleri** (hepsi isteğe bağlı):

| Parametre | Açıklama |
| --- | --- |
| `status` | `ProjectStatus` (`Active`, `Closed`, …) |
| `phase` | Her kayıt tam olarak bir aşamadadır (karar 3). `Request` → onay bekleyen talepler: aktif ya da ertelenmiş (`Postponed`, D2) ve mevcut adımı akışın proje bölümünden önce (yeni yazılım projesinde bölüm 1–2). `Project` → geri kalan her şey: proje bölümündeki aktif projeler ve bütün kapanmış kayıtlar (talep aşamasında kapanmış olanlar dahil). Yalnızca aktif projeler için `phase=Project&status=Active`. Ayrıntı: [process-api.md](process-api.md) → "Talep mi, proje mi" |
| `search` | Proje No (birebir: `14`, 114'ü bulmaz; ek geliştirmeleri `14 / EG-01` de bulunur) ya da proje adında veya talep sahibinde (firma / birim) geçen metin (büyük/küçük harf duyarsız) |
| `businessAnalystId` | İş analisti |
| `parentProjectId` | Yalnızca bu projenin ek geliştirmeleri ("Ek Geliştirmeler" sekmesi) |
| `acceptsAddOns` | `true`: yalnızca ek geliştirme açılabilecek projeler (formdaki "İlgili proje" listesi; karar D3-4) |
| `page`, `pageSize` | Sayfalama |

**Sıralama:** en yeni proje önce (Proje No azalan); ek geliştirmeler ana projesinin hemen önünde, yeniden eskiye.

## DTO'lar

### Okuma

```jsonc
// ProjectListItemDto
{
  "id": 1,
  "code": "14",                                     // Proje No
  "name": "Saha Servis Mobil Uygulaması",
  "customerName": "Anadolu Enerji A.Ş. (örnek)",   // Talep sahibi (firma / birim)
  "requestType": "NewProject",
  "status": "Active",
  "currentStep": { "id": 30, "code": "14", "stageOrder": 3, "stageShortTitle": "Geliştirme" }, // aktif değilse null
  "businessAnalyst": { "id": 1, "fullName": "Elif Yılmaz" },                                   // atanmadıysa null
  "level": 3,           // seviye belirlenmediyse null
  "priority": "High",   // proje kabul edilmediyse null
  "requestDate": "2026-09-01",
  "dueDate": "2027-02-07"
}

// ProjectDto = ProjectListItemDto alanları +
{
  "description": "Saha teknisyenlerinin iş emirlerini mobilde alması...",
  "parentProject": null,                               // ek geliştirmede { "id": 1, "code": "14", "name": "…" }
  "source": "External",
  "requestChannel": "Email",
  "requestChannelOther": null,                         // yalnızca "Other" kanalında dolu
  "requesterName": "Saha Operasyon Müdürü",          // Talebi ileten kişi
  "requesterContact": "saha.operasyon@ornek.com",     // girilmediyse null
  "notes": null,                                       // girilmediyse null
  "requiresOffer": true,
  "projectManager": { "id": 3, "fullName": "Ayşe Demir" },  // atanmadıysa null
  "createdBy": { "id": 1, "fullName": "Elif Yılmaz" },      // Talebi kayda alan
  "createdAt": "2026-09-01T09:00:00Z",
  "updatedAt": null
}

// UserLookupDto — GET /users?role=BusinessAnalyst (yalnızca aktif kullanıcılar, ada göre sıralı)
{ "id": 1, "fullName": "Elif Yılmaz", "role": "BusinessAnalyst" }
```

### Yazma

```jsonc
// CreateProjectDto (POST) ve UpdateProjectDto (PUT) — aynı alanlar
{
  "name": "Bayi Sipariş Portalı",
  "description": "Bayilerin sipariş vermesi ve durumunu takip etmesi.",
  "source": "External",
  "requestChannel": "Email",
  "requestChannelOther": null,           // "Other" seçilince zorunlu
  "requestType": "NewProject",
  "parentProjectId": null,               // ek geliştirmede ait olduğu proje (requestType: "AdditionalModule")
  "customerName": "Ege Gıda Dağıtım Ltd.",
  "requesterName": "Satış Direktörü",
  "requesterContact": "0232 000 00 00",   // isteğe bağlı
  "notes": null,                          // isteğe bağlı
  "requiresOffer": true,
  "businessAnalystId": 1,     // isteğe bağlı
  "projectManagerId": null,   // isteğe bağlı
  "requestDate": "2026-11-05",
  "dueDate": "2027-03-01"     // isteğe bağlı
}
```

| Alan | Kural |
| --- | --- |
| `name` | Zorunlu, en fazla 200 karakter |
| `description` | Zorunlu, en fazla 2000 karakter |
| `source`, `requestChannel`, `requestType` | Zorunlu |
| `parentProjectId` | `requestType = AdditionalModule` ise zorunlu, değilse boş olmalı (400). Proje karar D3-4'e uymalı. PUT'ta mevcut değerle aynı gönderilir (D3-5) |
| `requestChannelOther` | `requestChannel = Other` ise zorunlu, en fazla 200 karakter; diğer kanallarda saklanmaz (`null`) |
| `customerName`, `requesterName` | Zorunlu, en fazla 200 karakter |
| `requesterContact` | İsteğe bağlı, en fazla 200 karakter (e-posta ya da telefon; biçim kontrol edilmez) |
| `notes` | İsteğe bağlı, en fazla 2000 karakter |
| `requiresOffer` | Zorunlu (`true` / `false`). Gönderilmezse 400, sessizce `false` sayılmaz |
| `businessAnalystId` | İsteğe bağlı; aktif bir **İş Analisti** olmalı |
| `projectManagerId` | İsteğe bağlı; aktif bir **Proje Yöneticisi** olmalı |
| `requestDate` | Zorunlu (form bugünü önerir) |
| `dueDate` | İsteğe bağlı; `requestDate`'ten önce olamaz |
| `source`, `requiresOffer` (yalnızca PUT) | Kayıt akışın bu iki bilgiye bağlı ilk adımına geldiyse değiştirilemez (karar D1-3) |

Metin alanlarının başındaki ve sonundaki boşluklar kırpılır; yalnızca boşluktan oluşan metin "girilmemiş" sayılır
(isteğe bağlı alanlarda `null` olarak saklanır).

### Proje No

Düz bir sıra numarası: `1`, `2`, `3`… Yeni talep, **yeni yazılım projesi akışındaki kayıtların en büyük numarası + 1**'i alır;
yıl değişince sıfırlanmaz. Numara bir kez verilir, değişmez. JSON'da ve veritabanında metin olarak tutulur (`"code": "14"`),
çünkü ek geliştirmeler (D3) ana projenin numarasıyla gösterilecek (`14 / EG-01`).

Süreç iyileştirme, kaynak planlama ve faturalama kayıtları bu sırayı kullanmaz; kendi kodlarını kendi işlerinde (E5, B6, B7) belirler.

İki talep aynı anda aynı numarayı alırsa (`Code` benzersiz) sunucu yeni numarayla **kendisi tekrar dener** (en fazla 3 kez);
yine olmazsa 409 döner. Açık konulardan farkı: talep formu uzun olduğu için kullanıcıdan tekrar göndermesi istenmez.

## Hata durumları

| Durum | Kod | Örnek `detail` |
| --- | --- | --- |
| Proje bulunamadı | `404` | "Proje bulunamadı." |
| Talebi İş Analisti olmayan biri açmaya çalıştı | `403` | "Talebi yalnızca İş Analisti açabilir." |
| Alanlar geçersiz | `400` | `errors.name`: "Proje adı zorunludur." |
| "Diğer" kanalı yazılmadı | `400` | `errors.requestChannelOther`: "Diğer talep kanalı yazılmalıdır." |
| Teklif bilgisi gönderilmedi | `400` | `errors.requiresOffer`: "Teklif hazırlanıp hazırlanmayacağı belirtilmelidir." |
| Ek geliştirmede proje seçilmedi | `400` | `errors.parentProjectId`: "Ek geliştirmenin ait olduğu proje seçilmelidir." |
| Ek geliştirme açılamayacak proje | `400` | "Ek geliştirme yalnızca kabul edilmiş (Projeler'deki) ya da tamamlanmış bir projeye açılabilir." |
| Ek geliştirmenin projesi değişti / türü çevrildi | `400` | "Ek geliştirmenin ait olduğu proje değiştirilemez." |
| Seçilen kişi uygun değil | `400` | "Seçilen iş analisti aktif bir İş Analisti değil." |
| Bitiş tarihi talep tarihinden önce | `400` | `errors.dueDate`: "Bitiş tarihi talep tarihinden önce olamaz." |
| Proje aktif değil (güncelleme) | `409` | "Proje aktif değil; bilgileri değiştirilemez." |
| Talep kaynağı / teklif bilgisi ilk koşullu adımdan sonra değişti | `409` | "Talep kaynağı ve teklif bilgisi 4. adıma gelindikten sonra değiştirilemez." |
| Aynı anda kaydedildi / numara çakıştı | `409` | "Proje bu arada değiştirildi. Sayfayı yenileyin." |

## Bildirim noktaları

`INotificationService` üzerinden ([process-api.md](process-api.md) → Bildirim noktaları):

| Olay | Kime | Mesaj örneği |
| --- | --- | --- |
| Projeye iş analisti veya proje yöneticisi atandı (yeni talep ya da değişiklik) | Atanan kişi (işlemi yapan kendisi değilse) | "19 · Bayi Sipariş Portalı projesine iş analisti olarak atandınız." |

## Proje özeti (Faz 5 · F1)

Proje detayında "Genel Bilgiler" sekmesinin üstünde. Projenin kendi kayıtlarından o an hesaplanır; yeni tablo yok, hiçbir şey saklanmaz.
Plan: [phase-5-plan.md](phase-5-plan.md) → F1. Okuma: giriş yapmış her kullanıcı; proje yoksa 404.

```jsonc
// ProjectSummaryDto — GET /projects/{projectId}/summary
{
  "openIssues": {
    "open": 4, "inProgress": 2, "closed": 9,
    "overdue": 1,                 // kapanmamış ve termini geçmiş
    "closedLast30Days": 3,        // kapanma tarihi bugünden 30 gün öncesi ya da sonrası
    "byType": [ { "type": "Question", "count": 3 }, { "type": "Action", "count": 2 } /* … her tür, sıfırlar dahil */ ]
  },
  "risks": { "high": 1, "medium": 2, "low": 0, "closed": 1 },          // açık + izlenen riskler seviyesine göre
  "requirements": { "draft": 3, "inReview": 1, "approved": 5, "cancelled": 0 },
  "documents": { "approved": 2, "tracked": 12 },                         // takip edilen = "Gerekli değil" olmayan türler
  "workload": [                                                          // kapanmamış açık konular, sorumluya göre
    { "userId": 1, "name": "Elif Yılmaz", "open": 3, "overdue": 1 },
    { "userId": null, "name": "Müşteri BT", "open": 2, "overdue": 0 }    // sistem dışı sorumlu
  ]
}
```

| # | Karar |
| --- | --- |
| F1-1 | Açık konular **durumuna ve türüne** göre gösterilir. Planda "önceliğine göre" yazıyor ama açık konuların öncelik alanı yok; tür dağılımı kullanıldı |
| F1-2 | Açık risk = `Open` ve `Monitoring`; seviye risk modülündeki kuralla (olasılık × etki: 1–7 düşük, 8–14 orta, 15–25 yüksek) |
| F1-3 | Takip edilen doküman: bütün doküman türleri, "Gerekli değil" işaretlenenler hariç; henüz kaydı olmayan tür takip edilir ve başlanmamış sayılır |
| F1-4 | Ekip iş yükü: kapanmamış açık konular sorumluya göre; ekip üyesi kullanıcı kimliğiyle, sistem dışı kişi kayıttaki adıyla. En çok açık konusu olan önce, eşitse en çok gecikmesi olan, sonra ada göre. Gösterge panelinin iş yükü (F2) aktif projelerdeki bekleyen adımları da sayar |
| F1-5 | Ekranda her kutu ilgili sekmeyi açar (Açık Konular, Riskler, Gereksinimler, Dokümanlar) |

Kod: `Isdlc.Application/Projects/` → `IProjectSummaryService`, `ProjectSummaryService`, `ProjectSummaryRules` (saf; her sayım veritabanısız test edilir).
Ekran: `features/projects/project-summary`.

## Kod yerleşimi

| Katman | Dosyalar |
| --- | --- |
| `Isdlc.Domain/Projects/` | `Project`, enum'lar (mevcut) |
| `Isdlc.Application/Projects/` | `IProjectService`, `ProjectService`, DTO'lar, `ProjectFilter`, Proje No üretimi |
| `Isdlc.Api/Controllers/` | `ProjectsController` (`/api/v1/projects`) |
| `Isdlc.Application/Identity/`, `Isdlc.Api/Controllers/` | `UserLookupDto`, `GET /users` (karar 5) |

## Ekranlar (frontend)

| Ekran | Yer | Not |
| --- | --- | --- |
| Proje listesi | `features/projects/project-list` | Filtreler, arama, sayfalama |
| Talep formu (yeni / düzenle) | `features/projects/project-form` | Talep Kayıt Formu'nun sırasıyla; doğrulama hataları alan altında. Kaynak ve teklif bilgisi değiştirilemiyorsa alan kilitli ve nedeni yazılı |
| Proje detayı | `features/projects/project-detail` | Üstte özet, altta sekmeler. Ek geliştirmede ait olduğu proje üstte bağlantı olarak görünür |

**Proje detayı sekmeleri:** her sekme `projectId` alan ayrı bir bileşendir; sahibi kendi modülünü yazar.

| Sekme | Bileşen | Sahibi |
| --- | --- | --- |
| Genel Bilgiler | `Projects` | Dide |
| Süreç | `app-project-process` | Dide (Faz 4) |
| Talep Analizi | `features/request-analysis` | Dide (Faz 4 · E3) |
| Ek Geliştirmeler (yalnızca yeni yazılım projesinde) | `features/projects/add-on-list` | Dide (D3) |
| Açık Konular | `features/open-issues` | Erva |
| Toplantı Tutanakları | `features/meetings` | Erva |
| Seviye & Kabul, Risk, Gereksinimler, Dokümanlar, Kayıt | Faz 2–3 | Modül sahibi |

## Yapay zekâ: e-postadan talep taslağı (Faz 5 · F6)

Yeni talep formunda **"E-postadan doldur"**: İş Analisti talebin geldiği e-postayı yapıştırır, yapay zekâ formu doldurur,
kişi kontrol edip normal şekilde kaydeder. Hiçbir şey kaydedilmez. Durum: **taslak.** Sorumlu: Erva.
Plan: [phase-5-plan.md](phase-5-plan.md) → F6. Ajan kuralları: [ai-vision.md](ai-vision.md) (yalnızca sahte veri).

| İstek | Açıklama | Başarılı cevap |
| --- | --- | --- |
| `POST /agents/request-draft` | E-postadan talep formu önerisi | `200` `RequestDraftDto` |

- **Yetki:** talebi açabilen kişi, yani aktif İş Analisti; diğerleri `403` ("Talebi yalnızca İş Analisti açabilir.").
- **Gönderilen:** yalnızca e-posta metni ve bugünün tarihi (göreli tarihler için). E-posta adresi, telefon, IBAN ve TCKN
  modele gitmeden gizlenir, cevaptaki yer tutucular backend'e dönmeden geri konur; iletişim bilgisi bu yüzden doğru gelir.
- Servis ayarlı değilse ya da cevap vermiyorsa `503` (tutanak asistanıyla aynı mesajlar). `GET /agents/status` cevabındaki
  `requestAssistantEnabled` düğmenin görünüp görünmeyeceğini söyler.

```jsonc
// İstek
{ "emailText": "Kimden: Ayşe Kaya <ayse.kaya@ornek.com>
Konu: Depo stok takip ekranı
..." }   // zorunlu, en fazla 20000

// RequestDraftDto (alanların hepsi boş olabilir; boş alan "e-postada yok" demektir)
{
  "name": "Depo stok takip ekranı",               // en fazla 200
  "description": "Depodaki ürünlerin anlık stok durumunun izlenmesi isteniyor...",  // en fazla 2000
  "customerName": "Örnek Lojistik A.Ş.",           // talep sahibi firma / birim, en fazla 200
  "requesterName": "Ayşe Kaya",                    // en fazla 200
  "requesterContact": "ayse.kaya@ornek.com",       // e-posta ya da telefon, en fazla 200
  "requestType": "NewProject",                     // RequestType; e-posta bir türü açıkça söylemiyorsa null
  "requestDate": "2026-11-18",                     // e-postanın tarihi; yoksa null (form bugünü bırakır)
  "dueDate": "2026-12-31",                         // istenen bitiş; yoksa null
  "notes": "Mobil cihazdan da erişim istendi.",     // açıklamaya girmeyen ek bilgi, en fazla 2000
  "warnings": ["Talep sahibi firma e-postada açıkça yazmıyor; imzadaki alan adından tahmin edildi."],
  "modelName": "gemini-2.5-flash"
}
```

| Kural | Açıklama |
| --- | --- |
| Uydurma yok | Model yalnızca e-postada geçen bilgiyi yazar; geçmeyen alan `null` |
| Sınırı aşan alan | Formun sınırını aşan metin ya da bilinmeyen tür `null` gelir; gerisi kullanılır |
| `dueDate` | `requestDate`'ten önceyse `null` ve uyarı |
| Kanal | Form kanalı **E-posta** yapar; taslakta yoktur |
| Formda kalan | Kaynak (iç / dış), teklif, gizlilik sözleşmesi, analist ve proje yöneticisi: kişi seçer |
| Ek geliştirme | `AdditionalModule` önerilirse ait olduğu projeyi kişi seçer; model proje seçmez |

**Ekran:** yeni talep formunun üstünde katlanır bir "E-postadan doldur" kutusu (yalnızca yeni talepte ve servis açıkken).
"Yapay zekâ ile doldur" yalnızca kişinin henüz doldurmadığı alanları doldurur; uyarılar kutunun altında görünür.

## Açık konular

1. **Proje No nereden başlayacak?** Şirketin Proje Kayıt Listesi'nde (032) numara verilmiş projeler varsa uygulamanın
   numaraları onlarla çakışır. Şimdilik 1'den başlar; analistlerden mevcut son numara öğrenilirse başlangıç numarası
   ayar olarak eklenir.
2. **Talep türü (`requestType`)**: D3'te `NewProject` / `AdditionalModule` hangi akışa girileceğini belirler. `CompanyProduct` ve
   `Support` bugün yeni yazılım projesi akışına girer; BT destek gibi akışlar gelince kendi akışlarına bağlanır.
3. **Ek geliştirme numarası** (`14 / EG-01`): akış görselinde biçim yazmıyor; analistlere teyit ettirilecek (phase-4-plan.md → Açık konular 4).
