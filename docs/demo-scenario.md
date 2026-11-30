# Uçtan Uca Demo Senaryosu

Platformun baştan sona gösterimi: bir talebin e-postadan açılıp süreçte ilerlemesi, projede çalışılması ve aynı uygulamayı
kullanan ikinci bir şirketin açılıp kendi akışını kurması. Süre: yaklaşık **36 dakika**. Sorumlu: Erva.
Durum: **Faz 4, 5 ve 6 ile baştan yazıldı** (Faz 5 · F10 ve Faz 6 · T8), **Faz 7 ile güncellendi** (A11: yetkiler, talep
alanları, akış düzenleme). Denendiği tarih ve kapsam en altta.

Anlatılacak hikâye: *"Bir talep sisteme girdiği andan itibaren şirketin kendi akışında kimin ne yapacağı belli: sistem
sırayı, yetkiyi ve onayları takip ediyor, sırası gelene haber veriyor. Seviye, uygunluk, riskler, toplantılar ve açık
konular projenin içinde. Yapay zekâ öneri hazırlıyor, kaydı kişi yapıyor. Aynı uygulamayı başka bir şirket de kendi
kullanıcıları ve akışlarıyla kullanabiliyor; iki şirket birbirinin hiçbir kaydını görmüyor. Şirket, kimin ne yapacağını,
talep formunu ve akışını kod yazmadan kendisi değiştiriyor."*

## Hazırlık (demodan önce)

| # | Ne | Nasıl |
| --- | --- | --- |
| 1 | **Temiz veritabanı** | `docker compose down -v` ve `docker compose up -d`, sonra API'yi başlat. Akışlar, 7 Ithinka kullanıcısı, Platform Yöneticisi ve örnek projeler baştan yüklenir. Whisper modelini yeniden indirmemek için yalnızca veritabanı volume'ünü silmek yeterli: `docker compose rm -sf mssql`, `docker volume rm isdlc_isdlc-mssql-data`, `docker compose up -d mssql` |
| 2 | Gizli ayarlar | `Jwt:SigningKey` ve `Identity:TestPassword` tanımlı olmalı (README → Backend) |
| 3 | Yapay zekâ servisi | `ai/.env` içinde `GEMINI_API_KEY`, sonra `docker compose --profile ai up -d --build`. Yeni talep formunda "E-postadan doldur (yapay zekâ)" görünüyor mu kontrol et |
| 4 | Uygulama | API (`dotnet run --project backend/src/Isdlc.Api`) ve frontend (`frontend` klasöründe `npm start`): http://localhost:4200 |
| 5 | **Üç tarayıcı penceresi** | 1: normal pencere, **Elif Yılmaz** (Analiz adımları). 2: gizli pencere, **Mert Kaya** (Onay ve karar). 3: başka bir tarayıcı (ya da ikinci profil), **Platform Yöneticisi** (`platform@isdlc.local`). Aynı tarayıcının iki gizli penceresi oturumu paylaşır; üçüncü kişi için ayrı tarayıcı gerekir |
| 6 | Metinler | Aşağıdaki "Sahte e-posta" ve "Sahte toplantı notu" panoya hazır olsun. Ses kaydı denenecekse sahte bir kayıt (kendi sesinle okunmuş not) hazırla |
| 7 | Prova | Senaryoyu bir kez baştan sona dene; sonra 1. adımı tekrarla |

**Yalnızca sahte veri kullanılır.** E-posta ve toplantı notları yapay zekâ servisine gönderilir; gerçek müşteri bilgisi girme.
Parolalar belgeye yazılmaz: Ithinka kullanıcılarının parolası ekipçe belirlenen test parolasıdır, yeni şirketin yöneticisinin
geçici parolası demo sırasında ekranda üretilir.

### Demodaki kişiler

| Kişi | Şirket · yetki | Ne yapar |
| --- | --- | --- |
| Elif Yılmaz (`elif.yilmaz@isdlc.local`) | Ithinka · Analiz adımları | Talebi e-postadan açar, süreci yürütür: uygunluk, seviye, tutanak, açık konu, risk |
| Mert Kaya (`mert.kaya@isdlc.local`) | Ithinka · Onay ve karar, Şirket Yöneticisi | Teklifi onaylar (10. adım); zildeki "onayınızı bekliyor" bildirimiyle gelir |
| Ayşe Demir | Ithinka · Proje yönetimi adımları | Talebin proje yöneticisi; 9. adımı (zaman ve kaynak planı) yapar |
| Can Öztürk | Ithinka · Geliştirme | Toplantı notunda aksiyon sahibi; profili ve iş yükü gösterilir |
| Platform Yöneticisi (`platform@isdlc.local`) | Şirketi yok | Yeni şirketi açar; şirketlerin kayıtlarını göremez |
| Deniz Aydın (`deniz.aydin@ornek-lojistik.example`) | Örnek Lojistik A.Ş. · Şirket Yöneticisi; yetkisiz açılır, kendine Analiz adımları verir | Demo sırasında açılır; kullanıcı ekler, yetki verir, talep alanı ve akışa adım ekler, talebi yürütür |
| Ece Kurt (`ece.kurt@ornek-lojistik.example`) | Örnek Lojistik A.Ş. · Onay ve karar | Demoda Deniz ekler; giriş yapmaz |

## Akış

Her bölümde: **Ekran** → **Yapılacak** → **Görülmesi gereken** → *Anlatım notu*.

### 1. Giriş ve gösterge paneli (2 dk)

Pencere 1 → Elif.

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 1.1 | Giriş | Elif olarak giriş yap | Üst barda "Specta · Ithinka" ve "Elif Yılmaz" |
| 1.2 | Gösterge Paneli | Göster | "Merhaba, Elif"; özet kartları, **Bana bekleyen adımlar** (her satır projenin Süreç sekmesine gider), **Ekip iş yükü** (kişi başına açık konu ve bekleyen adım), aşamalara göre aktif kayıtlar ve seviye dağılımı, son hareketler |
| 1.3 | Menü → Süreç Kütüphanesi | Göster | Beş akış (Yeni Yazılım Projesi 19 adım, Ek Modül 17, Süreç İyileştirme 8, Kaynak Planlama 8, Faturalama 6). Yeni Yazılım Projesi: 4 aşama, 4 karar noktası, 1 onay adımı; 4. adımda "Yalnızca dış talepte · Teklif hazırlanacaksa" ve "Hayır ise: Talep kapanır — Reddedildi" |

*Anlatım: "Şirketin akışları sisteme veri olarak girildi: her adımın sorumlusu, onaycısı, 'Hayır' cevabında ne olacağı ve
hangi koşulda atlanacağı tanımlı. Ekranlar bu tanıma göre çalışıyor."*

### 2. E-postadan talep (3 dk)

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 2.1 | Menü → Talepler → "+ Yeni talep" | **E-postadan doldur (yapay zekâ)** bölümünü aç, sahte e-postayı yapıştır, **Yapay zekâ ile doldur** | 10–15 saniye sonra form dolar: talep türü yeni yazılım projesi, proje adı, talep tarihi (e-postadaki tarih), talep sahibi *Demo Lojistik A.Ş.*, talebi ileten *Hakan Yıldız*, iletişim, açıklama, notlar, kanal E-posta. **Talep Kaynağı boş kalabilir**: "Dış Talepler (Müşteri)"yi elle seç. Model her seferinde birebir aynı cevabı vermeyebilir |
| 2.2 | Yeni talep | Proje adını *Saha Ekibi Stok Takibi* yap (model daha uzun bir ad önerebilir), **Talebi kaydet** | Proje sayfası açılır: **No 20**, durum Aktif, mevcut adım **1 · Talep ve Ön Analiz**. Üstte proje özeti kartları (açık konular, riskler, gereksinimler, dokümanlar, ekip iş yükü) |
| 2.3 | Proje → **Düzenle** | Proje yöneticisi: Ayşe Demir, **Değişiklikleri kaydet** | Başlıkta "Proje yöneticisi: Ayşe Demir". Ayşe'ye "… projesine proje yöneticisi olarak atandınız." bildirimi gider |

*Anlatım: "Yapay zekâ kayıt açmaz, formu doldurur; kontrol edip kaydeden kişidir. E-posta adresi ve telefon modele gitmeden
gizlenir."*

*Yedek:* Yapay zekâ "servis yoğun" derse formu elle doldur (alanlar 2.1'deki gibi). Uygulamanın geri kalanı etkilenmez.

### 3. Süreç, uygunluk ve seviye (6 dk)

Proje → **Süreç** sekmesi.

| # | Yapılacak | Görülmesi gereken |
| --- | --- | --- |
| 3.1 | 1, 2 ve 3. adımlarda "Adımı tamamla" | Her adım "Tamamlandı", mevcut adım 4. Süreç geçmişi alta yazılır |
| 3.2 | 4. adımı oku | Karar adımı: "Evet → sonraki adım" ve "Hayır → talep kapanır (Reddedildi)". Bu adım yalnızca dış taleplerde görünür; iç talepte atlanır |
| 3.3 | **Seviye & Uygunluk** sekmesi → "Müşteri uygunluğu · Akış 4": 10 soruya 0–10 puan ver (8, 7, 8, 6, 5, 7, 8, 8, 6, 7) | Başlıkta **70 / 100 · Şartlı uygun**; altında "Sonuç bir öneridir; kararı iş analisti 4. adımda verir" |
| 3.4 | Süreç → 4. adım: "Evet → sonraki adım" | Mevcut adım 5 |
| 3.5 | Seviye & Uygunluk → "Seviye belirleme · Akış 5": 26 soruda her birinin ortadaki seçeneğini seç | **Doküman seviyesi: Seviye 2**, **Araştırma süresi: 5 gün** (13/13 ve 13/13 soru) |
| 3.6 | **"Seviyeyi projeye uygula"** | "Projede: Seviye 2 · 5 gün — Önerilen sonuç projeye uygulanmış." Genel Bilgiler'de de Seviye 2 |
| 3.7 | Süreç → 5. adımı tamamla | Mevcut adım **6 · Talep anlaşılır** |

*Anlatım: "Uygunluk ve seviye şirketin kendi formlarındaki sorulardan, eşikleri de form tanımından hesaplanıyor; sistem
öneri veriyor, kararı kişi veriyor."*

*Not:* Bir cevap kaydedilirken butonlar bir an kilitlenir; çok hızlı tıklanırsa ikinci tıklama alınmaz. Sakin sırayla seç.

### 4. Toplantı, yapay zekâ ve açık konular (5 dk)

Proje → **Toplantı Tutanakları** → "+ Tutanak oluştur".

| # | Yapılacak | Görülmesi gereken |
| --- | --- | --- |
| 4.1 | Tür: Analiz Oturumu, tarih: bugün, tutanağı yazan: Elif Yılmaz | — |
| 4.2 | *(İsteğe bağlı)* **Ses kaydından metne çevir** → sahte kayıt | Kayıt metne çevrilip "Ham toplantı notları"na eklenir: "… dakikalık kayıt metne çevrilip notlara eklendi". Kayıt bilgisayarda işlenir, dışarı gönderilmez. Birkaç saniyelik kayıt birkaç saniyede çevrilir; ilk çağrıda model indirilecekse daha uzun sürer. Metni okuyup düzelt, sonra 4.3'teki notu yapıştır |
| 4.3 | Ham notlara sahte toplantı notunu yapıştır → **Yapay zekâ ile karar ve aksiyonları çıkar** | Yarım dakika kadar sürer ("Notlar inceleniyor…"). Sonra "1 karar ve 1 aksiyon forma eklendi". Karar (tablet desteğinin ilk fazda olmaması) karar kutusuna, aksiyon (mobil ekran taslakları) satır olarak dolar: **Can Öztürk** ekip üyesi olarak seçili, termin "cuma"nın tarihi. **Kişilere göre aksiyonlar**: "Can Öztürk · 1 aksiyon". Katılımcılar (Hakan Yıldız · Demo Lojistik dahil), gündem, özet ve sonraki adımlar boş alanlara önerilir. **Formda yeri olmayan öneriler**: bağımlılık (depo listesi, Demo Lojistik BT, "gelecek hafta salı"nın tarihi), soru (sayım farkı onay limiti, Hakan Yıldız), varsayım (telefon kamerası) |
| 4.4 | Katılımcıları ve gündemi kontrol et, **Tutanağı kaydet** | `TT-001` · "1 karar · 1 aksiyon · 1 aksiyon açık". Açık Konular'da `AK-001` (aksiyon, Can Öztürk, açık) ve `AK-002` (karar, kapandı), ikisinde de "Tutanak: TT-001" |
| 4.5 | **Açık Konular** sekmesi → "+ Kayıt ekle": tür Soru, konu *Saha ekibi çevrimdışı çalışabilmeli mi?*, sorumlu: Ekip üyesi açılır listesini göster | Her kişinin yanında iş yükü: "Can Öztürk · 1 açık konu". Sorumluyu seçip kaydet |
| 4.6 | `AK-001` satırında **Düzenle** → pencerenin üstündeki **Bağlantıyı kopyala** | Düğme "Kopyalandı" olur; bağlantıyı açan kişi doğrudan bu kayda gelir |

*Faz 7:* Tutanak girilmeden 6. adım tamamlanamaz. İstersen 4.1'den önce Süreç sekmesine bak: "Adımı tamamla" yerine
"En az bir toplantı tutanağı girilmeli · Tutanaklara git" görünür.

*Anlatım: "Yapay zekâ toplantıdan kimin neyi ne zamana yapacağını çıkarıyor, kişiyi ekipten eşleştiriyor; kaydeden yine kişi.
Sorumlu seçerken herkesin elindeki iş görünüyor."*

### 5. Risk, onay ve bildirim (5 dk)

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 5.1 | Süreç | 6 ve 7. adımları tamamla | Mevcut adım 8 · Riskler belirlenir |
| 5.2 | Riskler | "+ Risk ekle": *ERP stok servislerinin dokümantasyonu eksik*, Teknik, sorumlu Can Öztürk, olasılık 4, etki 4, önleyici aksiyon *Servis sahibiyle teknik çalıştay; POC ile doğrulama*. Kaydet | Listede `RSK-001`, *4 × 4*, **16 · Yüksek**; ısı haritasında 4 × 4 hücresinde 1 |
| 5.3 | Süreç | 8. adımı tamamla | Mevcut adım **9 · Zaman ve kaynak planlanır**; butonlar yerine "Bu adım için «Proje yönetimi adımları» yetkisi gerekir. Şirket yöneticinizden isteyin: Mert Kaya." Analist geçemez |
| 5.4 | Pencere 2 → Ayşe Demir | Zil: *"20 · RSK-001 yüksek risk (skor 16)"* ve atanma bildirimi. Proje → Süreç → 9. adımı tamamla | Mevcut adım **10 · Teklif ve Anlaşma**: "Bu adım Yazılım Departman Yöneticisi tarafından onaylanır." |
| 5.5 | Pencere 2 → çıkış, Mert Kaya | Zil: *"20 · 10 onayınızı bekliyor."* Bildirime tıkla. Süreç → 10. adım: seçenekler "Evet → sonraki adım", "Hayır → 9 adımına dön", "Talebi reddet…". **Evet** | Mevcut adım **11**. Bildirim okundu |

*Anlatım: "Sırası gelen kişiye sistem haber veriyor; kimse kendi işlemi için bildirim almaz. Onay adımını yalnızca onaycı
geçebilir."*

### 6. Projenin hafızası (3 dk)

Pencere 1 → Elif.

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 6.1 | Proje → **Zaman Çizelgesi** | Göster | En yeni önce: süreç adımları (kimin ne zaman yaptığı), tutanak, kararlar, "Kayıt açıldı · 20" |
| 6.2 | **Kayıt Geçmişi** | Göster | Alan bazında her değişiklik: eski → yeni değer, kim, ne zaman |
| 6.3 | Üst bardaki arama (Ctrl+K) | *stok* yaz | Projeler grubunda *20 · Saha Ekibi Stok Takibi*; tutanak, açık konu ve risk de aranabilir |
| 6.4 | Bir açık konunun sorumlusuna tıkla (Can Öztürk) | Profil | Uzmanlık alanları, "benimle nasıl çalışılır" notu, iş yükü, açık konuları ve bekleyen adımları |
| 6.5 | Menü → Projeler → **14** → **Ek Geliştirmeler** | Göster | *14 / EG-01 · Servis Formuna Müşteri İmzası*: devam eden projeye ek geliştirme kendi akışında, ana projenin numarasıyla |

*Anlatım: "Projede olan her şey tek yerde ve kayıtlar silinmiyor."*

### 7. İkinci şirket (6 dk)

Pencere 3 → Platform Yöneticisi.

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 7.1 | Giriş | `platform@isdlc.local` ile gir | Doğrudan **Şirketler** ekranı; menüde yalnızca bu var. Listede Ithinka (7 kullanıcı) |
| 7.2 | "+ Yeni şirket" | Ad *Örnek Lojistik A.Ş.*, kod *ornek-lojistik*; ilk yönetici *Deniz Aydın*, *deniz.aydin@ornek-lojistik.example*. Geçici parola form tarafından üretilir. **Şirketi aç** | Formda yöneticiye rol ya da yetki sorulmaz: "Hesap yetkisiz açılır; kişi süreçte de çalışacaksa kendine yetki verir." Açılınca: "Örnek Lojistik A.Ş. açıldı. İlk yönetici …, geçici parola …. Kişiye iletin; ilk girişte değiştirecek." Listede 1 kullanıcıyla yeni şirket |
| 7.3 | Çıkış → Deniz ile geçici parolayla giriş | — | **Parolanızı değiştirin**: "Geçici parolayla giriş yaptınız. Devam etmek için kendi parolanızı belirleyin." Başka bir sayfaya gidilemez. Yeni parola (en az 12 karakter) → panel |
| 7.4 | Gösterge Paneli | Göster | "Merhaba, Deniz"; her sayı 0; ekip iş yükünde yalnızca Deniz. Üst barda "Örnek Lojistik A.Ş." Menüde **Yönetim → Kullanıcılar, Talep Alanları, Şirket Ayarları** |
| 7.5 | Süreç Kütüphanesi | Göster | Aynı beş akış, şirketin kendi kopyası olarak; Deniz için **Akışı düzenle** düğmesi |
| 7.6 | Arama | *stok* yaz | **Sonuç bulunamadı.** Ithinka'nın projesi görünmez |
| 7.7 | Adres çubuğuna Ithinka projesinin adresini yapıştır (pencere 1'den kopyala) | — | **Proje bulunamadı.** |
| 7.8 | Talepler → "+ Yeni talep" | — | Form açılmaz: "Talep açmak için «Analiz adımları» yetkisi gerekir. Şirket yöneticinizden isteyin: Deniz Aydın." Yönetici de yetkisiz başlar |
| 7.9 | Yönetim → Kullanıcılar → Deniz → **Düzenle** | **Hazır set**: *İş Analisti*. Kaydet | Set yalnızca kutuları işaretler: **Analiz adımları**. Listede Deniz · "Şirket yöneticisi" · Analiz adımları. Yeniden giriş gerekmez |
| 7.10 | "+ Yeni kullanıcı" | *Ece Kurt*, *ece.kurt@ornek-lojistik.example*, hazır set *Yazılım Departman Yöneticisi*. Kaydet | Listede Ece Kurt · **Onay ve karar** · "Geçici parola"; "Geçici parola ver" düğmesi |
| 7.11 | Yönetim → Şirket Ayarları | İki anahtar da kapalı. Yalnızca **Yapay zekâ yardımcıları açık**'ı işaretle, kaydet | "Ayarlar kaydedildi." Tutanak formunda **Ses kaydından metne çevir** görünür; karar ve aksiyon önerisi ile e-posta yardımcısı kapalı kalır, çünkü metin dışarı gönderilmiyor |

*Anlatım: "Aynı uygulama, ayrı şirketler. Her şirket kendi kullanıcısını kendisi yönetiyor. Unvan yok, yetki var: kişiye
akışta ne yapacaksa o işaretleniyor; yetkisi olmayan ekranda kimden isteyeceğini görüyor. Yapay zekâya ne gönderileceğine
şirket karar veriyor: kayıt dışarı çıkmadan metne çevrilebilir, metnin dış modele gitmesi ayrı bir izin."*

### 8. Şirketin kendi akışı (6 dk)

Pencere 3 → Deniz. Örnek Lojistik'in Ege'deki taleplerinde depo yerinde incelenmeli; bunu şirket kendisi ekler.

| # | Ekran | Yapılacak | Görülmesi gereken |
| --- | --- | --- | --- |
| 8.1 | Yönetim → Talep Alanları → "+ Yeni alan" | Alan adı *Bölge* (anahtar kendiliğinden *bolge*), tür *Seçim*, seçenekler *Marmara*, *Ege*, *İç Anadolu* (her satıra bir), **Zorunlu**. Kaydet | Listede "1 · Bölge · Zorunlu · Marmara · Ege · İç Anadolu · bolge · Seçim · Aktif" |
| 8.2 | Süreç Kütüphanesi → **Akışı düzenle** → 1. aşamanın altında "+ Adım ekle" | Metin *Depo yerinde incelenir. Ege bölgesindeki taleplerde depo ziyaret edilir; görülenler ziyaret tutanağına yazılır.* Kim yapar: *Analiz adımları*. "+ Ön koşul ekle" → *En az bir toplantı tutanağı var*. "+ Kural ekle" → *Bölge* · *eşittir* · *Ege*. Kaydet | Aşamanın sonunda **Adım 10**, altında "Bölge = Ege" ve "Ön koşul: En az bir toplantı tutanağı var"; teklif adımları birer numara kayar (11, 12…) |
| 8.3 | Yeni adımda ↑ | Yedi kez ↑; 2. adımın altına gelince **Sırayı kaydet** | Kaydedene kadar "Sıra değişti ama henüz kaydedilmedi." Kaydedince yeni adım **Adım 3**, eski 3–9 4–10 olur |
| 8.4 | Talepler → "+ Yeni talep" | Formun sonunda **Şirkete Özel Bilgiler → Bölge \***. *Depo Stok Takibi*, talep sahibi *Ege Depo Birimi*, ileten *Selin Koç*, açıklama, e-posta, kurum içi. Bölge'yi boş bırakıp kaydet; sonra *Ege* seç, kaydet | Önce Bölge'nin altında "Bu alan zorunludur." Sonra **No 1**: numaralar her şirkette 1'den başlar |
| 8.5 | Süreç | 1. ve 2. adımı tamamla | Mevcut adım **3 · Depo yerinde incelenir**; "Adımı tamamla" yerine "Bu adımı tamamlamadan önce: En az bir toplantı tutanağı girilmeli." ve **Tutanaklara git** |
| 8.6 | **Tutanaklara git** → "+ Tutanak oluştur" | Tür *Müşteri Ziyareti*, dönüş tarihi, katılımcılar (Deniz Aydın; Selin Koç · Ege Depo Birimi), gündem. Kaydet; Süreç'e dön | `TT-001`. 3. adımda **Adımı tamamla** geldi; tamamlayınca mevcut adım 4 |
| 8.7 | "+ Yeni talep" | *Filo Bakım Takibi*, Bölge *Marmara*. Kaydet → Süreç | **No 2**; 3. adım "Atlanır · Bölge = Ege". Kural yalnızca Ege'de çalışır |

*Anlatım: "Şirket kendi formuna alan ekledi, kendi akışına adım ekledi ve sıraladı; adımın kimin işi olduğunu, ne olmadan
geçilemeyeceğini ve hangi taleplerde yapılacağını seçti. Kod değişmedi. Ön koşul sağlanmadan adım geçilemiyor; ekran ne
eksikse oraya götürüyor. Değişiklik yalnızca Örnek Lojistik'in akışında: Ithinka'nın akışı aynı."*

### Kapanış (1 dk)

Pencere 1 → Elif → Gösterge Paneli: **Son hareketler**'de demoda yapılanlar, **Yüksek riskler**'de `RSK-001`, **Ekip iş
yükü**'nde Can'ın açık konuları. Örnek Lojistik'in talepleri burada görünmez; Süreç Kütüphanesi'nde Ithinka'nın akışı
değişmemiştir (3. adım hâlâ "Talep kayda alınır"). Sonraki adım: şirket formlarının yapay zekâ ile doldurulması (DOCX; bkz.
[ai-vision.md](ai-vision.md)).

## Sahte e-posta

```
Kimden: Hakan Yıldız <hakan.yildiz@demolojistik.example>
Tarih: 24 Kasım 2026
Konu: Saha ekibi için stok sayım uygulaması

Merhaba,

Saha ekibimiz depolardaki stokları şu an kâğıda yazıp ofise taşıyor. Sayımın telefondan yapılabileceği, farkların
merkeze anında düşeceği bir uygulama istiyoruz. Yaklaşık 40 saha personeli kullanacak; ERP'deki stok servisleriyle
konuşması gerekiyor.

Bu konuyu bir toplantıda konuşabilir miyiz?

Hakan Yıldız
Operasyon Müdürü, Demo Lojistik A.Ş.
0212 555 00 00
```

## Sahte toplantı notu

```
Saha Ekibi Stok Takibi – Analiz toplantısı
Katılımcılar: Elif Yılmaz, Can Öztürk, Hakan Yıldız (Demo Lojistik)

Saha personeli stok sayımını telefondan girecek; tablet desteği ilk fazda olmayacak, karar verildi.
Depo listesini Demo Lojistik BT gelecek hafta salıya kadar gönderecek.
Mobil ekran taslaklarını Can Öztürk cuma gününe kadar hazırlayacak.
Sayım farklarının hangi tutardan sonra onaya düşeceği belli değil, Hakan Bey finansla konuşacak.
Barkod okuyucu olarak telefon kamerasının yeterli olacağı varsayılıyor.
```

## Bilerek gösterilmeyenler

| Konu | Neden |
| --- | --- |
| Süreç iyileştirme (`SI-001`) | Menü → Süreç İyileştirme → "+ Yeni öneri". Zaman varsa gösterilir; akışı ayrı bir hikâye |
| Talep Analizi sekmesi | Soru listesi uzun; soru gelirse açılıp gösterilir |
| Şirketi pasife alma | Platform Yöneticisi → Şirketler → Düzenle. Gösterilirse o şirketin açık oturumları en geç bir dakika içinde kapanır; demodaki Örnek Lojistik'le yap, Ithinka'yla değil |
| 10. adım onaylanınca Elif'e bildirim | Süreç bu olayda bildirim göndermez; yalnızca onay bekleyen adım, geri dönüş ve kapanış bildirilir ([process-api.md](process-api.md) → Bildirim noktaları) |

## Bir şey ters giderse

| Durum | Ne yapılır |
| --- | --- |
| Yapay zekâ bölümü görünmüyor | Servis kapalı ya da az önce açıldı. Sayfayı yenile; olmazsa elle gir |
| Yapay zekâ "servis yoğun" diyor | Model sağlayıcısı geçici olarak cevap vermiyor. Bir kez daha dene; olmazsa elle gir |
| Giriş yapılamıyor | Test parolası tanımlı mı (README); veritabanı sıfırlandıysa API'yi parola tanımlıyken yeniden başlat |
| İkinci şirkette giriş "E-posta veya parola hatalı" diyor | Geçici parola yanlış kopyalandı. 7.2'deki mesaj parolayı bir kez gösterir; mesajı kapatmadan kopyala |
| Seviye / uygunluk cevabı işaretlenmedi | Önceki tıklama kaydedilirken butonlar kilitliydi; bir saniye bekleyip tekrar tıkla |
| Zilde bildirim görünmüyor | Zil dakikada bir yenilenir; sayfayı yenile |
| Talep formu açılmıyor, "yetkisi gerekir" yazıyor | Beklenen davranış (7.8). Kullanıcılar'dan kişiye Analiz adımları verilir; yeniden giriş gerekmez, sayfayı yenile |
| Yeni adım yerinde durmuyor | ↑ / ↓ sırayı yalnızca ekranda değiştirir; **Sırayı kaydet** denmeden kaydedilmez (8.3) |
| "Akış bu arada değişti; sayfayı yenileyin." | Aynı akış başka bir pencerede de düzenlendi. Sayfayı yenile, değişikliği tekrar yap |
| "Proje bu arada başka bir adıma geçti" | İki pencerede aynı projede işlem yapıldı; ekran kendini yeniler, devam et |

## Denendi

Bütün adımlar temiz veritabanında, uygulamada denendi; tablolardaki ekran metinleri ve bildirimler bu denemelerden alındı.

- **25 Kasım 2026:** 1, 2.2, 2.3, 3, 4.5, 5, 6, 7. Yapay zekâ adımları denenemedi: Gemini gün boyu 503 döndü.
  Denerken bulunan hata: yalnızca "yapay zekâ açık" olan şirkette ses kaydı düğmesi görünmüyordu (7.10); #174 ile düzeltildi.
- **26 Kasım 2026 (prova):** 2.1–2.3, 3, 4.1–4.6 ve Ithinka'nın Şirket Yöneticisi (Mert Kaya: Kullanıcılar ve Şirket
  Ayarları açılıyor). Prova sırasında ses kaydı ekrandan değil, aynı API ucuna kısa bir sahte kayıt gönderilerek denendi
  (`POST /projects/{id}/meetings/transcript`); düğme 7.10'da ekranda denenmişti. Bulunanlar: e-posta yardımcısı talep kaynağını
  boş bırakabiliyor (2.1), tutanak önerisi yarım dakika kadar sürüyor (4.3), kayıt bağlantısı açık konunun düzenleme
  penceresinde (4.6). Belge bunlara göre düzeltildi.
- **30 Kasım 2026 (Faz 7):** 7.3–7.5, 7.8–7.10 ve 8 ekranda denendi. 7.2'de şirket API ile açıldı (Platform Yöneticisi
  ekranı 25 Kasım'da denenmişti; ilk yönetici alanlarındaki yeni açıklama koddan alındı). 8.6'daki tutanak API ile girildi
  (tutanak formu 4. bölümde denendi); 8.7'deki talep API ile açılıp Süreç sekmesinde bakıldı. Bulunanlar (#197 ile düzeltildi):
  kural etiketi alanın adı yerine anahtarını gösteriyordu ("bolge = Ege"); sayfa dili `en` olduğu için büyük harfli
  başlıklarda "İ" yerine "I" çıkıyordu ("ŞIRKETE ÖZEL BILGILER", "YETKILER").
