# Sözlü Sınav Hazırlık Notları (3–15. Hafta)

Ezberleme; kodu açıp **kendi cümlelerinle** anlatabilecek hâle gel.

## 3. Hafta — Kurulum, Mimari ve Veri Modeli

**1) Katmanlı mimariyi neden tercih ettin?**
Her katman tek bir işi yapıyor: Web istekleri alıp sayfa gösteriyor, Business kuralları uyguluyor, Data veritabanıyla
konuşuyor, Entities ortak veri sınıflarını tutuyor. Böylece bir yeri değiştirmek diğerlerini bozmuyor ve iş kuralları
HTML'den bağımsız olduğu için test edilebiliyor (13. haftada bunun faydasını gördüm). Bağımlılık tek yönlü.

**2) İlişki türlerini (1-1, 1-N, N-N) örnekle açıkla.**
1-N: bir öğretmenin çok sorusu var (`Soru.OgretmenId`), bir sorunun çok şıkkı var. N-N: bir soru birden çok kazanımı
ölçebilir, bir kazanım birden çok soruda olur → `SoruKazanim` ara tablosu. Sınav–soru da N-N (`SinavSoru`, ilişkiye ait
`SiraNo` ve `Puan` ile). 1-1 projede yok; olsaydı ör. kullanıcı–profil ayrımı olurdu.

**3) Bu projede hangi varlıklar birincil anahtar taşıyor, neden?**
Kendi başına var olan her varlık `Id` (otomatik artan) taşıyor: Kullanıcı, Kazanım, Soru, Seçenek, Sınav, Sonuç, Cevap.
Ara tablolar (`SoruKazanim`, `SinavSoru`) **birleşik anahtar** kullanıyor: `(SoruId, KazanimId)` — aynı eşleşme iki kez olamasın.

**4) Klasör yapını hangi mantıkla kurdun?**
Her katman ayrı proje: `SoruBankasi.Entities`, `.Data`, `.Business`, `.Tests` ve web projesi. Web içinde MVC'nin
standart yapısı: `Controllers`, `Views/<Controller>`, `Models` (form modelleri), `wwwroot` (CSS/JS). Dokümanlar `docs`'ta.

**5) .gitignore neden gereklidir, neler eklenmemeli?**
Derleme çıktıları (`bin`, `obj`), Visual Studio ayarları (`.vs`), kullanıcıya özel dosyalar (`*.user`) ve **gizli bilgiler**
depoya girmemeli. Derleme çıktısı her bilgisayarda yeniden üretilir, gizli bilgi (API anahtarı, parola) herkese açılır.
Bu yüzden API anahtarı User Secrets'ta.

## 4. Hafta — Veritabanı ve Veri Erişim Katmanı

**1) Bir tabloya neden indeks ekledin / eklemedin?**
İndeks, kitabın sonundaki dizin gibi: aramayı hızlandırır ama her eklemede güncellenmesi gerekir. Sık filtrelenen
`Soru.Tip`, `Soru.Zorluk` ve aranan `Kullanici.Email`'e ekledim. Email ve kazanım kodu **benzersiz** indeks: aynı değer iki kez giremez.
Uzun metin alanlarına (soru metni) eklemedim: o alanda eşitlik araması yapılmıyor.

**2) Yabancı anahtar kısıtı ne işe yarar?**
Referans bütünlüğü: var olmayan bir öğretmene soru eklenemez. Silmede davranış seçtim: soru silinince etiketleri silinir
(Cascade), sınavda kullanılan soru ve sorusu olan kazanım silinemez (Restrict).

**3) N-N ilişkiyi nasıl modelledin?**
Ara tablo + birleşik birincil anahtar. EF Core'da `HasKey(x => new { x.SoruId, x.KazanimId })` ve iki tarafa `HasOne/WithMany`.

**4) Migration neden kullanılır?**
Veritabanı şemasının sürüm kontrolü: her model değişikliği bir migration dosyası olur, sırayla uygulanır, geri alınabilir.
Başka bir bilgisayarda aynı şema tek komutla (veya açılışta `Migrate()` ile) oluşur. Elle SQL yazıp unutma riski yok.

**5) Bir CRUD işleminin SQL'ini açıkla.**
`_db.Sorular.Where(s => s.OgretmenId == id && s.Zorluk == 2).ToListAsync()` →
`SELECT ... FROM Sorular WHERE OgretmenId = @p0 AND Zorluk = @p1`. EF Core **parametreli** sorgu üretir; bu yüzden SQL
enjeksiyonu olmaz. Ekleme `INSERT`, `SaveChanges` tek işlem (transaction) içinde çalışır.

## 5. Hafta — Kimlik Doğrulama

**1) Parolayı neden hash'liyoruz, tuz (salt) nedir?**
Veritabanı çalınsa bile parolalar okunamasın diye. Hash tek yönlüdür. Tuz, her parolaya eklenen rastgele bir değerdir;
aynı parolanın iki farklı hash'i olur, hazır hash tabloları işe yaramaz. BCrypt tuzu kendisi üretip hash'in içine koyar.
→ `HesapService.KayitAsync` (`HashPassword`), `GirisAsync` (`Verify`).

**2) Oturum ve token farkı nedir?**
Oturumda bilgi sunucunun şifrelediği bir cookie'de, tarayıcı bunu her istekte otomatik gönderir. Token'ı (JWT)
istemci saklar ve başlıkta kendisi gönderir; daha çok API ve mobilde kullanılır. Biz MVC sitesi olduğumuz için cookie kullandık.

**3) Rol tabanlı erişimi nasıl uyguladın?**
Girişte rol cookie'ye claim olarak yazılıyor. Controller'larda `[Authorize(Roles = "Ogretmen")]` var. Menüdeki gizleme
sadece görünüm; asıl kontrol controller'da.

**4) Başarısız giriş denemesinde ne oluyor?**
Genel bir mesaj ("e-posta veya parola hatalı") veriliyor, sayaç artıyor. 5 hatada hesap 5 dakika kilitleniyor.
Başarılı girişte sayaç sıfırlanıyor.

**5) Yetkisiz kullanıcı korumalı sayfaya giderse ne olur?**
Giriş yapmamışsa giriş sayfasına, girişten sonra da istediği sayfaya dönüyor. Giriş yapmış ama öğrenciyse
"Yetkisiz Erişim" (403) sayfası açılıyor.

## 6. Hafta — Soru Bankası

**1) Soru–kazanım ilişkisini nasıl modelledin?**
N-N. `SORUKAZANIM` ara tablosu, birleşik birincil anahtar `(SoruId, KazanimId)`. Soru silinince etiketleri de siliniyor
(Cascade); sorusu olan kazanım silinemiyor (Restrict).

**2) Açık uçlu ve çoktan seçmeli soruları nasıl ayırdın?**
`Soru.Tip` alanı: `CoktanSecmeli` / `AcikUclu`. Çoktan seçmelide en az 2 şık ve tek doğru şık zorunlu. Açık uçluda şık
yok, onun yerine AI değerlendirmesinde kullanılacak `AnahtarNoktalar` zorunlu. Formda tür değişince ilgili alan açılıyor.

**3) Filtrelemeyi hangi sorguyla yaptın?**
`SoruService.ListeleAsync`: Her dolu filtre sorguya bir `Where` olarak ekleniyor, hepsi VE ile bağlanıyor. Kazanım filtresi
N-N üzerinden: `s.SoruKazanimlar.Any(sk => sk.KazanimId == id)`. Sorgu veritabanında tek seferde çalışıyor.
Tür ve zorluğa indeks ekledim.

**4) Zorluk alanını neden ekledin?**
Sınav oluşturucu kolay/orta/zor dengesini kurabilsin ve öğretmen zorluğa göre filtreleyebilsin diye (1-3).

**5) Aynı soru birden çok kazanıma bağlanabilir mi, nasıl?**
Evet, ara tablo sayesinde. Formda birden çok kazanım kutusu işaretlenebiliyor. Örnek veride "asal sayılar kümesi"
sorusu hem önerme hem küme kazanımına bağlı.

## 7. Hafta — Otomatik Sınav (şablon sorular)

**1) Seçim algoritmanı anlat.** → `docs/sinav-algoritmasi.md`
Ön kontrol → tohumla karıştır → kazanımları sırayla dolaş (round-robin) → her kazanımdan kotası dolmamış zorlukta bir
soru al → istenen sayıya ulaşınca kolaydan zora sırala ve puanları dağıt.

**2) Dengeyi nasıl sağladın?**
Kazanım dengesi: round-robin, her turda her kazanımdan en fazla bir soru. Zorluk dengesi: her zorluğun kotası tutuluyor,
kotası en çok kalan zorluk önce seçiliyor.

**3) Tekrarları nasıl önledin?**
Seçilen Id'ler `HashSet`'te. Ayrıca veritabanında `SINAVSORU`'nun birleşik anahtarı aynı soruyu iki kez kabul etmez.

**4) Tohum (seed) ne işe yarar?**
`new Random(tohum)` her seferinde aynı sayı dizisini üretir. Tohumu sınavla kaydettiğim için aynı tohum ve aynı havuzla
aynı sınav yeniden üretilebilir (kontrol, itiraz, test için).

**5) Yeterli soru yoksa ne oluyor?**
Seçimden önce her zorluk kontrol ediliyor ve "yeterli zor soru yok: istenen 5, bankada 4" gibi açık bir hata veriliyor.

## 8. Hafta — Ara Sürüm

**1) Mimarini özetle.** Web (Controller + View) → Business (servisler, algoritma) → Data (EF Core) → SQL Server.
Entities ortak proje. Bağımlılık tek yönlü.

**2) Hangi modül hangi veriyi nereden alıyor?** Giriş → `Kullanicilar`; soru bankası → `Sorular`, `Secenekler`,
`SoruKazanimlar`, `Kazanimlar`; sınav oluşturucu → soru bankasının havuzu, sonucu `Sinavlar` + `SinavSorular`'a yazar.

**3) En çok zorlandığın entegrasyon?** *(Kendi deneyimini anlat.)* Örnek: soru–kazanım ilişkisini 1-N'den N-N'ye çevirmek;
entity, DbContext, servisler, filtre ve örnek veri birlikte değişti, yeni migration gerekti.

**4) AI'dan aldığın bir kodu satır satır açıkla.** `SoruSecici.Sec` metodunu seç.

**5) Sonraki aşama?** 9. hafta sınav uygulama + PDF, 10. hafta AI ön değerlendirme, 11. hafta AI zorluk tahmini, 12. hafta kazanım analizi.

## 9. Hafta — PDF Dışa Aktarma ve Sınav Uygulama

**1) PDF'i nasıl ürettin?**
QuestPDF kütüphanesiyle (NuGet, Community lisansı). `SinavPdfService.Olustur` sınavı (sorular + şıklarıyla) alıp
`Document.Create` ile A4 sayfa tanımlıyor: **Header** (başlık, tarih/süre/puan, ad-soyad ve numara alanı),
**Content** (numaralı sorular), **Footer** (Sayfa X / Y). `GeneratePdf()` bir `byte[]` döndürüyor;
`SinavController.Pdf` bunu `File(pdf, "application/pdf", dosyaAdi)` ile indiriyor. Lisans `Program.cs`'te bir kez ayarlanıyor.

**2) Türkçe karakter sorununu nasıl çözdün?**
Üç yerde kontrol ettim: (1) PDF'te Türkçe harfleri içeren font (Arial) — QuestPDF metni Unicode (UTF-8) işliyor;
(2) veritabanında `string` alanlar `nvarchar` (Unicode); (3) metin karşılaştırmada `tr-TR` kültürü ("I" → "ı").
Dosya adında sadece Windows'un yasakladığı karakterleri (`\ / : * ? " < > |`) siliyorum, Türkçe harfler kalıyor.
Test: "Çiğdem ılık şöför İŞÇİ ÖĞÜ" yazan soruyla PDF aldım.

**3) Cevapları nasıl sakladın?**
`SONUC` = öğrencinin bir sınavdaki kaydı (`SinavId + OgrenciId` benzersiz → tek giriş hakkı), `CEVAP` = her sorunun cevabı.
"Başlat"ta `Sonuc` açılıyor (başlangıç zamanı). Teslimde her soru için bir `Cevap` ekleniyor — **boş bırakılanlar dahil**.
Çoktan seçmelide `SecenekId` + puan hemen hesaplanıyor; açık uçluda metin kaydediliyor, puan öğretmen onayına kadar `null`.
Hepsi **tek `SaveChanges`** ile kaydediliyor: EF Core bunu tek transaction yapar, ya hepsi ya hiçbiri.
Çift teslim engelleniyor (`TeslimTarihi` doluysa). Sadece o sorunun şıkları kabul ediliyor (form elle değiştirilirse boş sayılır).
Tarayıcıda taslak (localStorage) tutuluyor: sayfa yenilenirse cevaplar kaybolmuyor.
→ `SinavUygulamaService.TeslimEtAsync`

**4) API çağrısı başarısızsa ne oluyor?**
PDF üretimi `try/catch` içinde: hata loglanıyor (`ILogger`), kullanıcıya "PDF oluşturulamadı: …" mesajı gösteriliyor,
uygulama çökmüyor. Sınavda soru yoksa baştan anlamlı hata veriliyor. (LLM API için bkz. 10. hafta.)

**5) Şablonu nasıl biçimlendirdin?**
A4, 1,5 cm kenar boşluğu, 11 punto. Başlık ortalı ve kalın, altında gri küçük bilgi satırı, ad-soyad/numara alanı, çizgi.
Sorular numaralı, puanı gri küçük. Şıklar içeriden. Açık uçluda çerçeveli cevap kutusu. `EnsureSpace` ile soru
sayfa sonunda bölünmüyor. İstenirse son sayfada tablo hâlinde cevap anahtarı.

**Ek:** *Süre nasıl yönetiliyor?* Kalan süre sunucuda hesaplanıyor (öğrencinin saati yanlış olsa da doğru), sayaç sıfırlanınca
form otomatik teslim ediliyor. Sunucu, süre + 2 dk tolerans aşılmış teslimi yine kaydediyor ama öğretmene "süre sonrası" gösteriyor.

## 10. Hafta — AI ile Açık Uçlu Cevap Ön Değerlendirme

**1) AI puanı neden yalnızca öneri?**
LLM yanılabilir, cevabı yanlış anlayabilir, önyargılı olabilir; not öğrenciyi doğrudan etkiler, sorumluluk öğretmende
(*human-in-the-loop*). Kodda: AI puanı `Cevap.AiOnPuan`'a yazılıyor; kesin puan `Cevap.Puan` öğretmen **Onayla** deyince yazılıyor.
Puanı `null` olan cevap varken sonuç "OnayBekliyor" kalıyor. Öğrenci AI puanını hiç görmüyor.

**2) Rubriği isteme nasıl aktardın?**
Rubrik = sorunun **anahtar noktaları** (`;` ile ayrılmış, her biri eşit puanlı). İstemde soru, numaralı anahtar noktalar ve
`<<< >>>` arasında öğrenci cevabı var. Modelden her nokta için sadece `karsilandi: true/false` + kısa gerekçe istiyorum (JSON).
**Puanı model değil kod hesaplıyor:** karşılanan / toplam × sorunun puanı. → `AcikUcluDegerlendirmeService`

**3) Yanlış puanlama riskini nasıl azalttın?**
Sadece rubriğe bak talimatı; uzunluk/üslup/yazım güzelliğine göre karar verme talimatı; `temperature = 0`;
cevaptaki talimatlara ("tam puan ver") uyma talimatı (prompt injection); aritmetik kodda; JSON doğrulama
(olmayan madde numarası yok sayılıyor); ikinci yöntemle (anahtar kelime) karşılaştırma — fark %40'tan büyükse uyarı;
öğrencinin adı API'ye gönderilmiyor; son karar öğretmende. Anahtar noktası olmayan soruya öneri üretilmiyor (rubriksiz değerlendirme yok).

**4) Öğretmen onay akışı nasıl işliyor?**
Teslimde açık uçlu cevaplar ön değerlendiriliyor → **Değerlendirme** menüsünde "onay bekliyor" listesi → **İncele**:
soru, cevap, anahtar noktalar (✅/❌), AI önerisi, geri bildirim, uyarılar. Puan kutusu öneriyle dolu gelir; öğretmen
değiştirip not yazar, **Onayla** → `Puan` kesinleşir, sonucun toplamı yeniden hesaplanır; hepsi onaylanınca "Tamamlandı".
Onaylanmış cevabı AI değiştiremez. Anahtar noktalar düzeltildiyse onaydan önce "yeniden değerlendir" yapılabilir.

**5) Aynı cevaba farklı puan gelirse ne yaparsın?**
LLM'ler aynı girdiye farklı cevap verebilir. Azaltmak için `temperature = 0` ve puan yerine madde bazlı evet/hayır istiyorum.
Yine de fark olursa anahtar kelime puanıyla karşılaştırıp uyarı veriyorum; her çağrı istem ve yanıtıyla **AI kullanım günlüğüne**
kaydedildiği için incelenebiliyor; nihai puanı öğretmen verdiği için öğrenciye tutarsız not gitmiyor.

**Ek:** *API çalışmazsa?* Anahtar yoksa, 30 sn zaman aşımı olursa, hata kodu veya bozuk JSON dönerse anahtar kelime yöntemine
düşülüyor ve öğretmene uyarı yazılıyor. Cevaplar AI'dan **önce** kaydedildiği için hiçbir şey kaybolmuyor.
*API anahtarı nerede?* User Secrets'ta; depoya konmuyor.

## 11. Hafta — AI Soru Zorluk Tahmini ve Yarı Otomatik Değerlendirme

**1) Zorluğu hangi verilerden tahmin ettin?**
Öncelik öğrenci verisi: soru en az 5 kez **kesin puanla** cevaplandıysa güçlük indeksi p = öğrencilerin o sorudaki
ortalama başarı oranı (aldığı / sorunun puanı). p ≥ 0,70 kolay, 0,40–0,70 orta, < 0,40 zor. Sadece **Tamamlandı**
sonuçlar giriyor. Veri yoksa yapay zekâya sorunun metni, şıkları (doğrusu işaretli), kazanımı veriliyor; o da yoksa basit kural
(metin uzunluğu, şık / anahtar nokta sayısı). → `ZorlukTahminService`, `MaddeAnalizi`

**2) Madde güçlüğü nedir?**
Bir sorunun (maddenin) öğrencilerin ne kadarınca doğru yapıldığı: p. Adı "güçlük" ama değeri büyüdükçe soru **kolaylaşır**.
Bir de **ayırt edicilik** (r) hesapladım: sınavda en başarılı %27'nin bu sorudaki başarısı eksi en başarısız %27'ninki.
r ≥ 0,30 iyi soru. r negatifse zayıflar daha çok yapmış demektir → cevap anahtarı yanlış olabilir, sistem uyarıyor.

**3) AI tahmini yanılırsa ne yaparsın?**
Tahmin sadece öneri (`TahminiZorluk`); sorunun asıl zorluğu öğretmen "Uygula" demeden değişmez. Veri biriktikçe AI
tahmini yerini veriye bırakıyor. AI'nın tahminini ayrıca saklıyorum (`AiZorlukTahmini`): veri gelince ikisini karşılaştırıp
**isabet oranını** gösteriyorum (tahmin doğrulama). 1-3 dışı veya bozuk yanıt reddediliyor, kurala düşülüyor.

**4) Yarı otomatik değerlendirme neyi hızlandırıyor?**
Toplu değerlendirme ekranında aynı soruya verilen bütün cevaplar alt alta, puan kutuları AI önerisiyle dolu geliyor.
Öğretmen sadece katılmadıklarını değiştirip tek tıkla onaylıyor; her cevap için ayrı sayfa açmıyor. Aynı soruyu yan yana
görmek puanlamayı tutarlı da yapıyor. "Yarı" otomatik: son karar yine öğretmenin, uyarılı cevaplar işaretsiz geliyor.

**5) Zorluk bankaya nasıl yansıyor?**
Tahmin önce `TahminiZorluk` alanına yazılıyor. Öğretmen tek soru için **Uygula** ya da "veriye dayalı tahminleri uygula"
derse `Soru.Zorluk` güncelleniyor; sonraki otomatik sınavlarda kolay/orta/zor dengesi bu yeni zorlukla kuruluyor.
Toplu uygulama sadece veriye dayalı tahminler için var; AI/kural tahminleri tek tek incelenmeli.

## 12. Hafta — Sonuç ve Kazanım Analizi

**1) Kazanım başarısını nasıl hesapladın?**
Kazanımı ölçen sorulardan **alınan puanların toplamı / alınabilecek puanların toplamı** × 100. Ortalamaların ortalamasını
almadım çünkü 15 puanlık soru 10 puanlıktan ağır basmalı. İki kazanımlı soru iki kazanıma da sayılıyor. → `KazanimHesaplayici`

**2) Hangi grafik türünü neden seçtin?**
Yatay çubuk grafik: kazanımlar kategoridir ve birbiriyle karşılaştırılır, uzun kodlar solda okunur. Pasta grafik
seçmedim çünkü kazanım yüzdelerinin toplamı 100 değil, bir bütünün parçaları değiller. Eksen hep 0–100 (kesik eksen
yanıltır). %50 / %70 eşik çizgileri var, değer renkle birlikte yazıyla da gösteriliyor (renk körleri için).

**3) Sınıf ortalamasını nasıl çıkardın?**
Sadece puanları kesinleşmiş (Tamamlandı) sonuçların toplam puanlarının ortalaması. Onay bekleyen bir öğrencinin
toplamı eksik olduğu için ortalamayı düşürürdü; onu dahil etmiyorum, sayısını ayrıca gösteriyorum.

**4) Rapor hangi kararlara yardımcı olur?**
Hangi kazanımın yeniden işlenmesi gerektiği (%50 altı), hangisinin pekiştirilmesi (%50–70), hangisinde geçilebileceği;
öğrenci × kazanım tablosuyla hangi öğrenciye hangi konuda destek verileceği; tek soruyla ölçülen kazanımın sonucunun
dikkatli yorumlanması gerektiği. AI özeti bunları cümleye döküyor (öğrenci adı gönderilmeden).

**5) Eksik veri raporu nasıl etkiler?**
Onay bekleyen açık uçlu cevabı 0 saysaydım başarı yapay olarak düşerdi (birim testteki örnekte %100 yerine %33 çıkardı). Bu yüzden
hesaba katmıyorum ve raporun üstünde "X cevap onay beklediği için hesaba katılmadı" uyarısı + toplu değerlendirmeye bağlantı
gösteriyorum. Rapor kesin verilerle sınırlı olduğunu açıkça söylüyor.

## 13. Hafta — Test ve Hata Ayıklama

**1) Birim ve entegrasyon testi farkı nedir?**
Birim testi tek bir sınıfı tek başına dener (ör. `MaddeAnalizi.Hesapla`), veritabanı yok, çok hızlı. Entegrasyon testi
parçaların birlikte çalışmasını dener: servis + EF Core + gerçek bir SQL veritabanı (bellek içi SQLite). Ör. "öğrenci
teslim eder → açık uçlu onay bekler → öğretmen onaylar → sonuç tamamlanır".

**2) Hangi senaryoları test ettin, neden?**
Riskli ve not etkileyen akışları: puan hesabı, seçim algoritması, AI puanının nota yansımaması, onay akışı, toplu onay,
sahiplik (başka öğretmen/öğrenci erişemiyor), kazanım raporu. Ayrıca hatalı girdiler: bozuk AI yanıtı, çift teslim,
elle değiştirilmiş form. Toplam 93 test. → `docs/test-raporu.md`

**3) Bir sınır durumu (edge case) örnekle.**
Güçlük indeksi tam 0,70 olan soru kolay mı orta mı? (Kolay — testte 0,70 ve 0,69 ayrı ayrı var.) Diğerleri: hiç anahtar
noktası olmayan soru (sıfıra bölme), yeterli zor soru olmayan havuz, puanı 0 tanımlanmış soru, karşılanan nokta sayısının
toplamdan büyük gelmesi.

**4) Bulduğun bir hatayı nasıl ayıkladın?**
Süre dolunca sınav "süre sonrası" sayılabiliyordu. Sayaç kodunu adım adım izleyince `alert()` penceresi kapatılana kadar
teslimin beklediğini gördüm (alert engelleyici). Sunucu 2 dk tolerans uyguladığı için gecikme geç teslim sayılıyordu. `alert`'i kaldırıp
mesajı sayfada gösterdim, teslim hemen yapılıyor. → `docs/hata-listesi.md` H2

**5) Neden %100 kapsam hedeflenmez?**
Kapsam "hangi satır çalıştı"yı ölçer, "doğru çalıştı mı"yı değil. Görünümler ve basit yönlendirmeler için test maliyeti
faydasından büyük. Önceliği iş kurallarına ve riskli akışlara verdim.

## 14. Hafta — Dokümantasyon, Arayüz İyileştirme, Dağıtım

**1) README'de hangi bölümler olmalı?**
Projenin ne yaptığı ve neden, özellikler, teknolojiler, **kurulum adımları**, örnek hesaplar, mimari, testlerin nasıl
çalıştırılacağı, dokümanlara bağlantılar, sürümler. Hedef: hiç tanımayan biri README'yi okuyup projeyi çalıştırabilsin.

**2) Ortam değişkenlerini neden kullanıyorsun?**
Aynı kod geliştirme, test ve canlı ortamda değişmeden çalışsın; sadece ayar değişsin. Gizli bilgiler (API anahtarı,
veritabanı parolası) koda ve Git deposuna girmesin. ASP.NET Core'da `YapayZeka__ApiAnahtari` gibi yazılır ve
`appsettings.json`'daki değeri ezer. Geliştirmede User Secrets kullanıyorum.

**3) Projeni başka biri nasıl çalıştırır?**
`docs/kurulum.md`: Visual Studio + .NET 10 + LocalDB → `.slnx`'i aç → `Add-Migration` (bir kez) → F5. Veritabanı ve örnek
veri açılışta otomatik oluşuyor. Sorun giderme tablosu da var.

**4) Hangi kullanılabilirlik iyileştirmesini yaptın?**
Menüde bulunulan sayfanın vurgulanması (`aria-current`), klavye kullanıcıları için "İçeriğe geç" bağlantısı ve görünür odak
çerçevesi, 404 için boş sayfa yerine anlaşılır hata sayfası, süre dolunca engelleyici `alert` yerine sayfa içi mesaj,
grafiklerde değerin renk dışında yazıyla da verilmesi, toplu değerlendirmede seçili sayaç ve "hepsini seç", raporlarda
eksik veri uyarısından ilgili sayfaya bağlantı, yazdırırken menünün gizlenmesi.

**5) Dağıtımda karşılaşabileceğin bir sorun nedir?**
Ör. LocalDB sadece geliştirme bilgisayarında var; sunucuda gerçek SQL Server ve ortam değişkeniyle bağlantı dizesi gerekir.
Ya da ortam değişkeni adında `:` yerine `__` yazmayı unutmak → API anahtarı okunmaz (uygulama çökmez, kural yöntemine
düşer). Tablosu: `docs/dagitim.md`.

## 15. Hafta — Final ve Savunma

**1) Sistemin tamamını uçtan uca anlat.**
Öğretmen kazanımları ve kazanım etiketli soruları girer → otomatik sınav oluşturur (kazanım/zorluk dengeli, tohumlu) →
PDF alır veya öğrenciler çevrim içi girer → teslimde çoktan seçmeliler hemen puanlanır, açık uçlular AI ile ön
değerlendirilir → öğretmen tek tek ya da toplu onaylar → kazanım raporu, öğrenci raporu, CSV/PDF → sonuçlardan soruların
gerçek zorluğu hesaplanıp bankaya yansıtılır → sonraki sınavlar daha dengeli olur. (Bir döngü.)

**2) Mimari kararlarının artı/eksilerini değerlendir.**
Artı: katmanlar sayesinde test edilebilirlik, hesap sınıflarının veritabanından bağımsız olması, tek `LlmIstemcisi`.
MVC sunucu tarafı HTML: basit, SEO/erişilebilirlik iyi. Eksi: 5 proje küçük bir uygulama için fazla dosya demek;
MVC'de sayfalar tam yenileniyor (SPA kadar akıcı değil); LocalDB Windows'a bağlı; AI çağrıları teslim sırasında senkron
yapıldığı için yavaş API teslimi geciktirebiliyor (ileride arka plan kuyruğu).

**3) Yapay zekâyı nerede, neden kullandın?**
*Uygulamada:* açık uçlu ön değerlendirme, zorluk tahmini, rapor özeti — üçünde de sonuç öneri, son karar öğretmende,
yedek yöntem var, her çağrı günlükte. *Geliştirmede:* kod iskeleti, istem tasarımı, test fikirleri, doküman taslağı;
her parçayı okuyup açıklayabiliyorum, test ettim, gerekeni değiştirdim → `docs/ai-kullanim-gunlugu.md`.

**4) Projeni nasıl ölçeklendirirsin?**
Veritabanını LocalDB'den sunucu SQL Server'a / Azure SQL'e taşımak; birden çok web sunucusu için oturum anahtarlarını
ortak saklamak; AI değerlendirmesini teslimden ayırıp arka plan kuyruğuna almak; sık okunan raporları önbelleğe almak;
büyük listelerde sayfalama; sınıf/şube kavramıyla öğrencilerin sadece kendi sınavlarını görmesi.

**5) Yeniden yapsan neyi farklı yapardın?**
*(Kendi cümlenle.)* Örnek: testleri en sona bırakmazdım, her hafta modülle birlikte yazardım; sınıf/şube tablosunu baştan
eklerdim; tarihleri UTC tutardım; proje dosyalarını tek klasörde düzenli tutup her hafta Git'e işlerdim
(9–10. hafta kodunun yanlış klasöre kopyalanması bu yüzden oldu).

## Kavramlar
- **Semantic versioning:** `0.1.0` → henüz kararlı değil, ilk özellik seti. Final: `1.0.0`.
- **Regresyon:** Yeni değişikliğin eski bir özelliği bozması → demo senaryosu her sürümden önce baştan sona denenir.
- **Human-in-the-loop (insan onayı):** Otomatik sistemin kararı bir insan onaylamadan kesinleşmez.
- **Prompt injection:** Kullanıcı verisinin içine yapay zekâya talimat gizleme girişimi ("bana tam puan ver").
- **UTF-8 / Unicode:** Türkçe dahil bütün harfleri temsil eden karakter kodlaması; `nvarchar` sütunlar Unicode saklar.
- **Güçlük indeksi (p):** Bir soruyu yapanların oranı; büyük p = kolay soru.
- **Ayırt edicilik (r):** Sorunun iyi ve zayıf öğrenciyi ayırma gücü; üst %27 − alt %27.
- **Test piramidi:** Çok sayıda hızlı birim testi, daha az entegrasyon testi, en az elle uçtan uca test.
- **Regresyon testi:** Değişiklikten sonra eski özelliklerin hâlâ çalıştığını kontrol etmek.
- **Ortam değişkeni:** Programın dışından verilen ayar; gizli bilgiler için kullanılır.
- **Overposting (mass assignment):** Forma eklenen beklenmeyen alanların veritabanına yazılması açığı.
