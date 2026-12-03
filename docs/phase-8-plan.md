# Faz 8 — Sabit akıştan görevlere

Bu dosya Faz 8'de yapılacak işleri, kimin neyi yapacağını ve işlerin sırasını anlatır.
Ortak kurallar için: [AGENTS.md](../AGENTS.md), ekip ve çalışma kuralları için: [PLANNING.md](../PLANNING.md).
Durum: **taslak, ekip onayı bekliyor** (1 Aralık 2026). Kararlar Dide ile konuşularak alındı; Erva ve Baran'ın onayı gerekiyor.
2 Aralık: Erva'nın incelemesiyle 7d, 17b, 21'deki işaret kuralı ve B2'deki test yardımcısı eklendi.

## 1. Neden

Faz 7 ile her şirket akışını ekrandan düzenleyebiliyor. Ama çalışma şekli hâlâ **sabit bir akış**:

- **Yeni şirket Ithinka'nın akışlarıyla başlıyor.** Şirket açılınca beş akış (yeni yazılım projesi, ek geliştirme, süreç
  iyileştirme, kaynak planlama, faturalama) kopyalanıyor. Kendi çalışma şeklini kurmak isteyen şirket önce bunları
  düzenlemek ya da kapatmak zorunda.
- **Proje adım adım, tek yolda ilerliyor.** Projede her an tek bir "mevcut adım" var (`Project.CurrentStepId`). Adım ya
  bekliyor ya tamamlandı; "devam ediyor", "incelemede" gibi ara durumlar yok. Aynı anda iki iş yürütülemiyor.
- **Akış şirket düzeyinde, proje düzeyinde değil.** Bir projeye o projeye özel bir iş eklenemiyor; akışı değiştirmek bütün
  projeleri etkiliyor.
- **Menüler ve ekranlar akışa göre kurulu.** Süreç sekmesi, Süreç Kütüphanesi, yetkiler, ön koşullar, atlama kuralları,
  gösterge paneli ve ekip iş yükü akışın adımlarına bakıyor.

Hedef, Linear gibi araçlardaki çalışma şekli: **her proje kendi aşamalarını ve görevlerini taşır.** Şirket, proje içinde
aşama (kilometre taşı) açar, altına görev ekler, göreve sorumlu, etiket, öncelik, termin ve belge verir; görev sabit bir
durum listesinde ilerler. Sıra sabit bir akıştan değil, görevler arasındaki bekleme bağlantılarından gelir: bir görev,
beklediği görevler bitmeden başlatılamaz.

**Bitiş koşulu:** Ekranlarla, kod değişmeden şunlar yapılabiliyor ve demo bunu gösteriyor:
1. Platform Yöneticisi yeni bir şirket açar; şirkete akış **kopyalanmaz**, şirket boş başlar.
2. Şirket yöneticisi kullanıcılarını ve etiketlerini ekler, soru setlerinin sorularını kendi girer.
3. Bir talep açılır; projede aşamalar ve altlarında görevler oluşturulur.
4. Göreve birden fazla sorumlu, etiket, öncelik ve termin verilir; PDF, Excel ya da Word belgesi eklenir.
5. Görev durumları arasında ilerler; beklediği görevler bitmeden başlatılamaz; "Onay gerekir" işaretli görevi yalnızca Onay
   yetkisi olan "Tamamlandı"ya alır.
6. Şirket kendi proje şablonunu kurar ve yeni projeyi bu şablondan açar. Ithinka da aynı genel özelliklerle çalışır;
   platformda Ithinka'nın akışlarına bağlı hiçbir şey kalmaz.

Akış motorunun kodu (Process modülü) kalmaz. Bütün testler yeşil.

## 2. Bugün akışa bağlı olanlar

| Konu | Bugün | Nerede |
| --- | --- | --- |
| Akış yapısı | `ProcessFlow`, `ProcessStage`, `ProcessStep`, `ProcessStepJump`, `StepRecord`; ön koşullar (A4), atlama kuralları (A5), akış düzenleme (A7, A8) | `Isdlc.Domain/Process`, `Isdlc.Application/Process` (17 dosya, ~2.550 satır), `ProcessFlowsController`, `ProjectProcessController`; frontend `features/process` |
| Projenin akışı | `Project.ProcessFlowId`, `CurrentStepId`, `StepRecords`, `RequiresOffer` (yalnızca atlama kuralında kullanılıyor) | `Project.cs`, `ProjectService`, `ProjectConfiguration` |
| Şirket açma | `ITenantTemplates.ApplyAsync()` akışları, doküman türlerini ve soru setlerini kopyalar | `TenantTemplates`, `DatabaseInitializer`, `TenantService` |
| Yetkiler | 6 yetki; asıl işleri adımı kimin tamamlayacağını kontrol etmek (`ProcessProgress`). Ayrıca talep açma, ret / erteleme, analist ve PM seçimi | `PermissionNames`, `PermissionMessages`, `PermissionPresets`, `ProjectService`, `DashboardService`, `TeamWorkloadRules`, `AgentService` |
| Gösterge paneli ve iş yükü | Projeleri mevcut aşamaya göre sayar; kişinin bekleyen adımlarını sayar | `DashboardService`, `TeamWorkloadService` |
| Zaman çizelgesi | Adım kayıtlarını (`StepRecord`) gösterir | `TimelineService`, `AuditService`, `AuditChangeReader` |
| Soru setleri | Set, iş tipine (akış şablon kodu) göre seçilir (`QuestionnaireRules.WorkTypeFor`) | `QuestionnaireRules`, `QuestionBankService` |
| Doküman takibi | Doküman türleri akış şablonlarıyla birlikte kopyalanır; ön koşul `DocumentApproved` bunlara bakar | `DocumentService`, `DocumentTypeConfiguration` |
| Süreç iyileştirme, ek geliştirme | Projenin türü akışın kullanımından (`ProcessFlow.UsedFor`) çıkar | `ProcessImprovementService`, `ProjectService` |
| Diğer | Arama, yapay zekâ bağlamı, özel alanın kuralda kullanılıp kullanılmadığı kontrolü | `SearchService`, `AgentService`, `CustomFieldService` |
| Testler | 47 test dosyası projeyi bir adımda bekleterek kurar (`TestProjects.CreateAsync(database, "4.7")`) ya da `ProcessService` kullanır | `tests/Isdlc.Application.Tests` |

## 3. Kararlar

### Görevler

| # | Konu | Karar |
| --- | --- | --- |
| 1 | Adlar | Arayüzde **Görev**, **Aşama**, **Etiket**, **Sorumlu**, **Durum**, **Öncelik**. Kodda `WorkItem`, `Milestone`, `Label`, `WorkItemAssignee`, `WorkItemStatus`, `WorkItemPriority`. Modülün kod adı `WorkItems` (frontend `work-items`). Arayüzde İngilizce hiçbir metin yok |
| 2 | Yapı | Görev bir projeye aittir; bir aşamaya bağlı olabilir ya da aşamasız durabilir. Aşama da projeye aittir (ad, açıklama, hedef tarih, sıra). Aşamalar ve görevler proje içinde istenen anda eklenir, düzenlenir, sıralanır |
| 3 | Durumlar | **Sabit, kodda enum.** Şirket durum ekleyemez ve adını değiştiremez. Her durumun bir kategorisi vardır; panel ve sayımlar kategoriye bakar (aşağıdaki tablo) |
| 4 | Sorumlu | Bir görevin **birden fazla sorumlusu** olabilir (`WorkItemAssignee`, görev başına sıfır ya da daha fazla kullanıcı). Sorumlu şirketin aktif kullanıcısıdır |
| 5 | Etiket | Şirket düzeyinde tanımlanır (ad, renk); Şirket yöneticisi **Yönetim → Etiketler**'den ekler, düzenler, pasife alır. Göreve birden fazla etiket verilir. Pasif etiket yeni göreve verilemez, eski görevde görünmeye devam eder |
| 6 | Öncelik | Sabit: **Yok, Acil, Yüksek, Orta, Düşük** |
| 7 | Kod | Görevin proje içinde sıra numaralı kodu vardır: `GRV-001` (risk ve açık konuyla aynı biçim) |
| 7a | Bekleme bağlantısı | Linear'daki "engelleniyor" ilişkisi: bir görev, aynı projedeki bir ya da daha fazla görevi **bekler** (`WorkItemDependency`: görev, beklediği görev). Beklediği görevlerin hepsi Tamamlandı, İptal Edildi ya da Mükerrer olmadan görev **Devam Ediyor, İncelemede ya da Tamamlandı'ya alınamaz**; Bekleyen ve Yapılacak arasında serbestçe gezer. Engel varsa 400 ve Türkçe mesaj: "Bu görev başlamadan önce şu görevler bitmeli: GRV-003 Kapsam onaylanır". Kural yalnızca durum değişirken bakılır; beklenen görev sonradan yeniden açılırsa başlamış görevler geri alınmaz |
| 7b | Bağlantının kuralları | Görev kendini ya da dolaylı olarak kendisini bekleyeni bekleyemez (döngü engellenir). Bağlantı yalnızca aynı projedeki görevler arasında kurulur. Bağlantıyı ekleyip kaldırmak **Proje Yönetimi** yetkisi ister; aksi halde herkes kaldırıp kuralı atlayabilir |
| 7c | Ekranda | Görev detayında "Beklediği görevler" ve "Bu görevi bekleyenler"; listede ve panoda engelli görevde kilit işareti. Görev eklerken **"Önceki göreve bağla"** tek tıkla bir önceki görevi bekletir; sıralı bir akış böylece hızlı kurulur. Bağlantılar proje şablonunda da kurulur ve şablondan proje açılınca kopyalanır |
| 7d | Toplu değişiklik | Linear'daki gibi seçilen görevlerin her birine **ayrı ayrı** uygulanır. Kurala (7a, 21) takılmayan görevler kaydedilir; takılanlar değişmez ve cevapta nedeniyle listelenir ("GRV-004: Bu görev başlamadan önce şu görevler bitmeli: GRV-003 Kapsam onaylanır"). Ekran kaç görevin değiştiğini ve hangilerinin neden değişmediğini gösterir |
| 8 | Silme | Görev ve aşama silinmez (AGENTS.md → Kayıt silinmez). Görev "İptal Edildi" ya da "Mükerrer" yapılır; aşama pasife alınır |

| Durum (ekranda) | Kodda | Kategori |
| --- | --- | --- |
| Bekleyen | `Backlog` | Bekliyor |
| Yapılacak | `Todo` | Başlanmadı |
| Devam Ediyor | `InProgress` | Başladı |
| İncelemede | `InReview` | Başladı |
| Tamamlandı | `Done` | Tamamlandı |
| İptal Edildi | `Canceled` | İptal |
| Mükerrer | `Duplicate` | İptal |

Yeni görev "Bekleyen" durumunda açılır. Görev "Tamamlandı"ya geçince `CompletedAt`, iptal kategorisine geçince `CanceledAt` yazılır.

### Belgeler (görev ekleri)

| # | Konu | Karar |
| --- | --- | --- |
| 9 | Nerede | Göreve, görevi girerken ya da sonradan **dosya eklenir** (`Attachment`: görev, özgün dosya adı, tür, boyut, saklama anahtarı; denetim alanları) |
| 10 | Saklama | Şimdilik **lokal diskte**: `IFileStorage` (Application) ve `LocalFileStorage` (Infrastructure); kök klasör yapılandırmadan (`Storage:RootPath`). Arayüz sayesinde ileride Azure Blob ya da S3'e geçilir. Dosya diskte şirket ve görev klasöründe, rastgele (GUID) bir adla durur; kullanıcının verdiği ad yalnızca veritabanında tutulur |
| 11 | Türler | PDF, Excel ve Word: `.pdf`, `.xlsx`, `.xls`, `.docx`, `.doc`. Uzantı ve içerik türü birlikte kontrol edilir. Makrolu dosyalar (`.xlsm`, `.docm`) kabul edilmez |
| 12 | Boyut | Kullanıcıya bir sınır gösterilmez. Teknik üst sınır **100 MB** (ASP.NET'in 30 MB varsayılanı yükseltilir); aşılırsa Türkçe bir hata döner |
| 13 | İndirme | Dosya yalnızca API üzerinden, giriş yapmış ve aynı şirketteki kullanıcıya verilir; disk klasörü dışarıya açılmaz |
| 13a | Kaldırma | Kaldırılan ek görevin listesinden kalkar; kaydı ve dosyası saklanır, değişiklik geçmişinde "X.pdf kaldırıldı" görünür (kayıt silinmez kuralı) |

### Akışın kaldırılması

| # | Konu | Karar |
| --- | --- | --- |
| 14 | Akış motoru | **Tamamen kalkar:** `ProcessFlow`, `ProcessStage`, `ProcessStep`, `ProcessStepJump`, `StepRecord` tabloları; `Project.ProcessFlowId`, `CurrentStepId`, `RequiresOffer`; ön koşullar, atlama kuralları, akış düzenleme; Süreç Kütüphanesi ve akış düzenleyici ekranları; Süreç sekmesi (yerini Görevler sekmesi alır) |
| 15 | Yeni şirket | **Boş başlar.** Akış, doküman türü ve soru seti kopyalanmaz. Şirket aşamalarını, görevlerini, etiketlerini ve sorularını kendi girer |
| 15a | Ithinka | **Platformda Ithinka'nın akışlarına bağlı hiçbir şey kalmaz.** Ithinka da diğer şirketler gibi aynı genel özelliklerle çalışır. Akış şablonları (`Seed/flows`) ve doküman türleri (`document-types.json`) silinir; Ithinka'nın akış adımları göreve çevrilmez. Ithinka'nın kullanıcıları ve soru setleri onun verisi olarak kalır |
| 15b | Proje şablonları | Linear'daki gibi **genel bir özellik**: şirket kendi şablonunu kurar (aşamalar, altlarındaki görevler; görevin etiketi, önceliği, "Onay gerekir" işareti). Yeni proje açılırken isteğe bağlı şablon seçilir. Platform hiçbir şirkete hazır şablon vermez |
| 15c | Doküman takibi | `Documents` modülü (proje içindeki sabit doküman listesi) **kalkar**. Doküman bir görevdir ("Proje Kapsam Dokümanı hazırlanır"); dosyası göreve eklenir, durumu görevin durumudur |
| 15d | Teklif alanı | Talep formundaki "Teklif hazırlanacak mı" (`Project.RequiresOffer`) **kalkar**. İsteyen şirket Talep Alanları'ndan kendi alanı olarak ekler |
| 15e | Talep formu | Yalnızca **NDA alanı** (`Project.RequiresNda`) kalkar; isteyen şirket kendi alanı olarak ekler. Kaynak, kanal, talep türü, talep sahibi, talebi ileten, talep tarihi ve notlar kalır. Formun tamamen şirkete bırakılması bu fazda yok |
| 15f | Süreç İyileştirme ve ek geliştirme | **Süreç İyileştirme** menüsü ve kaydı (`ProcessImprovement`) kalır; akışı yerine diğer projeler gibi aşama ve görevleri olur. **Ek geliştirme**, bir projeye bağlı alt proje olarak kalır (`ParentProjectId`, kodu `14 / EG-01`) |
| 16 | Projenin türü | Akışın kullanımı (`UsedFor`) yerine projede tür alanı: yeni talep, ek geliştirme, süreç iyileştirme. Süreç iyileştirme (`SI-001`) ve ek geliştirme (`14 / EG-01`) kodları bugünkü gibi kalır |
| 17 | Tek liste | **Talepler ve Projeler tek listede birleşir** (Linear gibi). Menüde yalnızca **Projeler** kalır; sayfanın üstünde **Talepler** (Değerlendirmede olanlar), **Aktif** ve **Tümü** sekmeleri olur. Talep ayrı bir kayıt değil, projenin durumudur. Talep formu "Yeni proje" formu olarak kalır. Bugünkü "akışın 3. aşamasına gelince proje olur" kuralı (`ProjectStageOrder`) kalkar |
| 17a | Projenin durumu | **Sabit**, kategorili (aşağıdaki tablo). Yeni kayıt "Değerlendirmede" açılır; durum elle değiştirilir. İlk görev başlayınca ekran projeyi "Devam Ediyor"a almayı önerir. Talep Ret / Erteleme Formu (`RequestDecision`) kalır; kaydedilince durum "Reddedildi" ya da "Ertelendi" olur. Akışın sonuna gelince kendiliğinden kapanma yerine proje elle kapatılır |
| 17b | Durumu kim değiştirir | Linear'daki gibi **şirketteki herkes**: Değerlendirmede, Planlandı, Devam Ediyor, Kaybedildi ve Yönlendirildi arasında yetki istenmez. İstisnalar: Reddedildi ve Ertelendi yalnızca Talep Ret / Erteleme Formu ile ve **Onay** yetkisiyle, bu durumlardan geri almak da Onay ister (karar 21); Tamamlandı'ya almak ve oradan geri açmak **Proje Yönetimi** ister (karar 20). Her durum değişikliği değişiklik geçmişinde görünür |

| Projenin durumu (ekranda) | Kodda | Kategori | Bugün |
| --- | --- | --- | --- |
| Değerlendirmede | `UnderReview` | Bekliyor | Talepler listesindeki kayıt |
| Planlandı | `Planned` | Planlandı | — (yeni) |
| Ertelendi | `Postponed` | Planlandı | `Postponed` |
| Devam Ediyor | `Active` | Başladı | Projeler listesindeki kayıt |
| Tamamlandı | `Closed` | Tamamlandı | `Closed` |
| Reddedildi | `Rejected` | İptal | `Rejected` |
| Kaybedildi | `Lost` | İptal | `Lost` |
| Yönlendirildi | `Redirected` | İptal | `Redirected` |

### Yetkiler

| # | Konu | Karar |
| --- | --- | --- |
| 18 | Liste | Altı yetki üçe iner ve anlamları değişir. **Satış, Geliştirme ve Test kalkar** (bunlar artık etiket). Ekran adları **Analiz**, **Proje Yönetimi**, **Onay** olur ("Analiz adımları", "Proje yönetimi adımları", "Onay ve karar" yerine) |
| 19 | Analiz | Talep açar; projenin iş analisti olabilir |
| 20 | Proje Yönetimi | Projede aşama ekler, düzenler, sıralar ve pasife alır; projeyi kapatır; projenin proje yöneticisi olabilir |
| 21 | Onay | Talebi reddeder, erteler, değerlendirmeye geri alır. Görevde **"Onay gerekir"** işareti vardır (`WorkItem.RequiresApproval`); işaretli görevi, hangi durumdan gelirse gelsin, "Tamamlandı"ya yalnızca Onay yetkisi olan alır. İşaretsiz görevi herkes kapatır. İşareti koymak ve kaldırmak da **Onay** yetkisi ister; aksi halde herkes işareti kaldırıp kuralı atlayabilir (7b'deki gibi) |
| 22 | Yetkisiz işler | Görev eklemek, düzenlemek, sorumlu ve etiket vermek, durumu değiştirmek (kural 21 dışında) ve belge eklemek şirketteki herkese açıktır. Eksik yetkide bugünkü gibi `ForbiddenException(PermissionMessages…)` |

### Menüler ve soru setleri

| # | Konu | Karar |
| --- | --- | --- |
| 23 | Menüler | Risk, Açık Konu, Tutanak, Gereksinim, Seviye ve Uygunluk **kalır ve her şirkette açıktır**; kullanmayan şirket boş bırakır. Akışla bağlantıları (ön koşullar) kopar |
| 24 | Soru setleri | Yeni şirkette **boş gelir**. Şirket yöneticisi için **soru seti düzenleme ekranı** yapılır: setlere soru, seçenek ve puan ekleme, sıralama, pasife alma; seviye ve uygunluk eşiklerini (`bands`) girme. Set türleri (seviye, uygunluk, talep analizi, risk analizi, iç onay) sabit kalır, çünkü ekranlar bunlara bakar. Ithinka'nın soruları olduğu gibi kalır |

## 4. Yapılacak işler

Her satır en az bir PR'dır. Sıra: sözleşme, sonra entity ve migration, sonra API, en son ekran.
Sorumlular **öneridir**; modül sahipliğine göre dağıtıldı. Process'in yerini alan `WorkItems` Erva'ya, akışın sökülmesi ve
dosya depolama altyapısı Dide'ye, yetkiler ve soru setleri Baran'a.

| No | İş | Sorumlu | Bağımlılık |
| --- | --- | --- | --- |
| B1 | *Yapıldı* ([work-items.md](work-items.md), #203). **Sözleşme:** `docs/work-items.md`. Bölüm 3'teki kararların uygulama ayrıntıları: entity'ler, uç noktalar, görev ve proje durum geçişi kuralları, bekleme bağlantısı kuralları, dosya kuralları, hata mesajları, kaldırılan tablo ve kolonların listesi. AGENTS.md'nin modül tablosu ve alan sözlüğü bu işle güncellenir | Dide | — |
| B2 | *Yapılanlar: saf kurallar (#202); entity'ler, migration, aşama / görev / bağlantı / etiket API'leri, bildirimler, `TestProjects.CreateAsync(database)` ve `TestWorkItems`. Adım isteyen test yardımcısı ve onu kullanan testler B8'de (#214) akışla birlikte kalktı.* **Görevler (backend):** `Milestone`, `WorkItem`, `WorkItemAssignee`, `Label`, `WorkItemLabel`; migration; aşama ve görev API'leri (proje içinde liste: duruma, aşamaya, etikete, sorumluya göre süzme; ekle, düzenle, sırala, toplu durum değiştirme (karar 7d)); etiket API'si; "Tamamlandı" kuralı (karar 21); bekleme bağlantıları ve durum kuralı (karar 7a, 7b; saf kural sınıfı, bütün kombinasyonlar veritabanısız test edilir); bildirim: göreve atanan kişiye ve beklediği görevler bitince bekleyen görevin sorumlularına. `IAudited` ve `IProjectRecord` ile denetim kaydı. **Test yardımcısı:** `TestProjects`'e projeyi adımsız kuran yol ve adım gerektirmeyen testlerin ona taşınması (Bölüm 7, Riskler) | Erva | B1 |
| B3 | *Yapıldı* (#205 depolama ve kurallar; ekler ve uç noktalar). **Dosya depolama (backend):** `IFileStorage`, `LocalFileStorage`, `Attachment`; yükleme, indirme, kaldırma uç noktaları; tür ve boyut kontrolü (karar 10–13) | Dide | B1 |
| B4 | *Yapılanlar: Görevler sekmesi (liste, pano, sağ tık menüsü, toplu seçim, sürükle-bırak, görev paneli, bekleme bağlantıları, aşamalar) ve Yönetim → Etiketler (#209); görev panelinde değişiklik geçmişi (`audit-logs?workItemId=`).* **Görevler ekranı:** proje detayında **Görevler** sekmesi. Duruma göre gruplu liste ve pano görünümü; aşamaya göre gruplama; satıra sağ tıklayınca Durum, Öncelik, Sorumlu, Termin, Etiketler, Aşama menüsü; görev detay paneli (açıklama, sorumlular, etiketler, bekleme bağlantıları, değişiklik geçmişi); engelli görevde kilit işareti ve "Önceki göreve bağla" (karar 7c); aşama ekleme ve sıralama. **Yönetim → Etiketler** ekranı | Erva | B2 |
| B5 | *Yapıldı* (görev panelinde Belgeler; yeni görevde dosyalar kayıttan sonra gönderilir; listede ve panoda ataş sayısı; değişiklik geçmişinde belge eklendi / kaldırıldı). **Belge ekleme ekranı:** görev formunda ve detayında dosya ekleme (sürükle bırak), ek listesi, indirme, kaldırma | Dide | B3, B4 |
| B6 | *Yapıldı: `WorkType` kalktı, her şirkette beş boş set (#221); düzenleme API'si; **Yönetim → Soru Setleri** ekranı (question-bank-api.md → B6).* **Soru seti düzenleme:** API ve **Yönetim → Soru Setleri** ekranı (karar 24). Setin iş tipine göre seçilmesi kalkar (bkz. Bölüm 7, Riskler) | Baran | B1 |
| B7 | *Yapılanlar: `ProjectTemplate`, şablon API'si (projeden şablon dahil), Yönetim → Proje Şablonları, yeni proje formunda şablon seçimi, Görevler sekmesinde "Şablon olarak kaydet". Örnek projelerin aşama, görev ve etiketleri (B8'den sonra).* **Proje şablonları:** şablon, şablon aşaması, şablon görevi ve şablon görevleri arasındaki bekleme bağlantıları; **Yönetim → Proje Şablonları** ekranı; yeni proje formunda şablon seçimi (karar 15b). Örnek projelerin (`sample-projects.json`, yalnızca geliştirme ortamı) genel örnek aşama ve görevlerle yeniden yazılması | Erva | B2 |
| B8 | *Yapıldı: proje durum kuralları (`ProjectStatusRules`, #206), NDA alanının kaldırılması; akışın sökülmesi (`feature/remove-process-flow`, migration `RemoveProcessFlow`). Kalan: belgelerdeki akış bölümleri (B11).* **Akışın sökülmesi (backend ve frontend):** karar 14–17a ve 15a, 15c–15f. Process modülü, akış şablonları ve doküman türleri (`Seed/flows`, `document-types.json`), `Documents` modülü ve sekmesi, "Teklif hazırlanacak mı" ve NDA alanları, Talepler ve Projeler'in tek listede birleşmesi ve yeni proje durumları, controller'lar, akış tabloları ve kolonları; şirket açmada şablon kopyalamanın kaldırılması; gösterge paneli ve ekip iş yükünün görevlere bakması; zaman çizelgesi, arama, yapay zekâ bağlamı, süreç iyileştirme, özel alanlar; `features/process` ve Süreç Kütüphanesi menüsü; test yardımcılarının (`TestProjects`) adımsız hale gelmesi ve 47 test dosyasının uyarlanması. **Kritik yol:** tek PR, açıkken akışa dokunan başka PR açılmaz | Dide | B2, B4, B7 |
| B9 | *Yapıldı: üç yetki (migration `RemoveSalesDevelopmentTestingPermissions`), ekran adları Analiz / Proje Yönetimi / Onay, akış mesajlarının (`ForStep`, `ForApproval`, `ForDecision`) kaldırılması, hazır setler (sonradan tamamen kaldırıldı: rol ya da hazır set yok, yetkiler kutularından tek tek verilir), seed'de geliştirici, test ve satış kullanıcıları yetkisiz. Görev kuralları B2 ve B8'de bağlanmıştı.* **Yetkilerin yeni anlamı:** karar 18–22. Satış, Geliştirme ve Test'in kaldırılması (migration), Proje Yönetimi ve Onay kurallarının görevlere bağlanması, kullanıcı formunda ve hazır setlerde üç yetki, yeni ekran adları (`PermissionNames.ToDisplayName`, karar 18), `PermissionMessages` metinleri | Baran | B8 |
| B10 | *Yapılanlar: Dide → Erva (B2, B4: #216), ayrım testleri (#220); Erva → Baran (B6, B9: `QuestionSetEditCrossTests`, `PermissionMeaningCrossTests`; kullanıcı formunun tanımsız yetkiyi reddetmesi düzeltildi).* **Çapraz testler:** her işin testlerini başkası yazar (aşağıdaki tablo). Ayrıca ayrım testleri: A şirketinin görevi, etiketi, eki ve soru seti B'de görünmez; B, A'nın dosyasını indiremez | Herkes | B2–B9 |
| B11 | *Yapılanlar (1. parça): `data-model.md` görevler, şablonlar ve eklerle yeniden yazıldı, akış tabloları çıktı; `process-api.md` silindi, ona giden bağlantılar düzeltildi; `configurability.md`'nin akış bölümleri (4, 5, 7) kaldırıldı; README'de seed, şirket açma, Yönetim menüsü, görev eklerinin klasörü ve bugünkü yetki kuralları. 2. parça: `projects-api.md` ve `process-improvement-api.md` akışsız yeniden yazıldı, `question-bank-api.md`'nin akışa bağlı kararları kapandı, `data-model.md`'de üç yetki, demo senaryosu Faz 8'e göre baştan yazıldı (yetkiler bölümünü B9 yazdı). Kalan: demo senaryosunun temiz veritabanında baştan sona provası.* **Belgeler ve demo:** data-model.md, README (şirket açma, yetkiler, belgelerin saklandığı klasör), API belgeleri, demo senaryosu. `process-api.md`, `configurability.md`'nin akış bölümleri kaldırılır | Erva | Hepsi |

### Çapraz testler

Kural aynı kalır (PLANNING.md → Birlikte çalışma kuralları): Erva → Baran'ın, Baran → Dide'nin, Dide → Erva'nın işleri.

| İşi yapan | İş | Testini yazan |
| --- | --- | --- |
| Erva | B2 görevler, B4 görevler ekranı, B7 proje şablonları | Dide |
| Dide | B3 dosya depolama, B5 belge ekranı, B8 akışın sökülmesi | Baran |
| Baran | B6 soru setleri, B9 yetkiler | Erva |

## 5. Ithinka'ya özel olanlar

Platformda Ithinka'nın akışlarına bağlı hiçbir şey kalmaz (karar 15a). Ithinka'nın akış verisi göreve çevrilmez; gerçek veri
yok (yalnızca sahte veriyle çalışılıyor), bu yüzden akış tabloları ve adım kayıtları migration'la kaldırılır.

| Bugün | Faz 8'de |
| --- | --- |
| Akış şablonları (`Seed/flows`, 5 dosya) | Silinir |
| Doküman türleri (`Seed/document-types.json`) ve Doküman takibi sekmesi | Silinir; doküman görev olur (karar 15c) |
| "Teklif hazırlanacak mı" | Kalkar (karar 15d) |
| Ithinka'nın kullanıcıları (`Seed/users.json`) | Kalır; yetkileri yeni üç yetkiye çevrilir (B9) |
| Ithinka'nın soru setleri | Ithinka'nın verisi olarak kalır; şablon olarak başka şirkete kopyalanmaz |
| Örnek projeler (yalnızca geliştirme ortamı) | Genel örnek aşama ve görevlerle yeniden yazılır (B7) |
| Talepler ile Projeler'in ayrımı (akışın 3. aşaması) | Kalkar; tek liste, talep projenin durumu (karar 17, 17a) |
| Talep formundaki NDA alanı | Kalkar; formun diğer alanları kalır (karar 15e) |
| Süreç İyileştirme, ek geliştirme | Kalır; akış yerine aşama ve görevleri olur (karar 15f) |

## 6. Sıra

```
Dalga 1       B1 sözleşme
Dalga 2       B2 görevler (backend) · B3 dosya depolama · B6 soru setleri (paralel)
Dalga 3       B4 görevler ekranı · B7 proje şablonları
Dalga 4       B5 belge ekranı
Dalga 5       B8 akışın sökülmesi (tek PR)
Dalga 6       B9 yetkiler
Dalga 7       B10 çapraz testler · B11 belgeler ve demo
```

- **Akış en son sökülür.** Görevler akışın yanında kurulur; B8'e kadar uygulama bugünkü gibi çalışır ve her dalga sonunda
  testler yeşil kalır (PLANNING.md → İlkeler 3). B2–B7 süresince Süreç sekmesi ile Görevler sekmesi yan yana durur.
- **B8 akışa dokunan her yere dokunur.** Faz 7'deki A2 gibi tek PR'da yapılır; açıkken akışa, yetkilere ya da `TestProjects`'e
  dokunan başka PR açılmaz.
- **B9 B8'den sonra gelir**, çünkü Satış, Geliştirme ve Test yetkileri B8'e kadar akış adımlarında kullanılıyor.

## 7. Riskler

| Risk | Önlem |
| --- | --- |
| B8 çok büyür ve testler uzun süre kırmızı kalır | Önce `TestProjects`'e adımsız bir yol açılır ve testler ona taşınır (B2'de); B8 yalnızca eski yolu siler. Akışı test eden dosyalar (`Process/`) silinir |
| Faz 7'deki emeğin çoğu kalkar (A2, A4, A5, A7, A8) | Bilinçli bir karar. Kalanlar: özel alanlar (A6), yapay zekâ modeli ve kullanımı (A9), yetki altyapısı (A2'nin yükleme ve mesaj yapısı) |
| Soru setleri akış koduna bağlı (`WorkType`) | Bugün bütün sorular tek iş tipinde (`new-software-project`), yani iş tipi seçimi hiçbir şeyi değiştirmiyor. B6'da `WorkType` kalktı (`RemoveQuestionWorkType`), sorular yalnızca talep kaynağına (`Subcategory`) göre seçilir; formlar yalnızca talep projelerinde; davranış aynı kaldı |
| Diske yazılan dosyalar yedeklenmez ve sunucu değişince kaybolur | Lokal deneme için kabul. Üretimden önce Blob'a geçiş ayrı iş; `IFileStorage` arayüzü bunun için |
| Dosya yolu üzerinden başka şirketin dosyasına erişim | Dosya adı kullanıcıdan alınmaz (GUID); indirme kaydı global filtreden geçerek okur; ayrım testi yazılır (B10) |
| Demo senaryosu ve README bugünkü akışı anlatıyor | B11'de baştan yazılır |

## 8. Bu faza alınmayanlar

- **Görev şablonları** (tek bir görevin varsayılan değerleri); proje şablonu bu fazda.
- **Alt görevler** ve bekleme dışındaki görev ilişkileri (ilgili, tekrarı).
- **Yorumlar ve @bahsetme.** Görevde açıklama ve değişiklik geçmişi var.
- **Döngüler (sprint), kayıtlı görünümler, klavye kısayolları, komut paleti.**
- **Gerçek zamanlı güncelleme** (başkasının değişikliğini sayfa yenilemeden görmek).
- **Durumları özelleştirme** (karar 3) ve **modülleri açıp kapatma** (karar 23).
- **Talep formunun tamamen şirkete bırakılması** (bütün alanların özel alan olması; karar 15e).
- **Risk, Gereksinim ve Açık Konu'nun görevlerle birleşmesi.**
- **Dosya önizleme ve sürümleme**, Blob depolama.
- **Ajanların görev üstlenmesi** ve entegrasyonlar (GitHub, Azure DevOps): Faz 9 ve sonrası.

## 9. Açık konular

1. **Kararlar ve sorumlular:** Bölüm 3 ve 4 Erva ve Baran'ın onayını bekliyor. Sorumlular öneridir; ekip onaylarken
   değiştirebilir.
