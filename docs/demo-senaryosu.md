# Demo Senaryosu — v0.1.0 (8. Hafta)

Süre: yaklaşık 5–6 dakika.

## 1. Kimlik doğrulama ve roller (1,5 dk)
1. **F5** → ana sayfa. Menüde sadece *Giriş* ve *Kayıt Ol* var.
2. Adres çubuğuna `/Soru` yaz → giriş sayfasına yönlendirilir (korumalı sayfa).
3. **Kayıt Ol:** `demo@ornek.com`, kısa parola dene → doğrulama mesajı. Sonra `Demo1234` ile kayıt ol.
4. Bu hesapla giriş yap → rozet **Öğrenci**, öğretmen menüleri görünmez.
   `/Soru` adresini elle yaz → **Yetkisiz erişim (403)**.
5. Çıkış → `ogretmen@ornek.com` ile 5 kez yanlış parola dene → **hesap kilitlendi** mesajı. (İsteğe bağlı)
6. `ogretmen@ornek.com` / `Deneme.1234` ile giriş → menüde *Kazanımlar, Soru Bankası, Sınavlar*.

## 2. Kazanım etiketli soru bankası (2 dk)
1. **Soru Bankası:** 16 örnek soru, kazanım rozetleri, tür ve zorluk görünür.
2. **Filtrele:** Kazanım = `M.9.2.1` → sadece küme soruları. N-N örneği olan
   "A = {x | x asal sayı ve x < 10}…" sorusunun hem `M.9.1.1` hem `M.9.2.1` rozeti var; iki kazanımın filtresinde de çıkar.
3. Tür = *Açık uçlu*, Zorluk = *Zor* → 2 soru.
4. **Yeni soru** (çoktan seçmeli): doğru şıkkı işaretlemeden kaydet → hata. Kazanım seçmeden kaydet → hata.
   Doğru doldurup **iki kazanım** seçerek kaydet.
5. **Yeni soru** (açık uçlu): türü değiştirince şıklar gizlenir, *anahtar noktalar* alanı açılır.

## 3. Otomatik sınav oluşturucu (2 dk)
1. **Sınavlar → Otomatik sınav oluştur.** Tabloda her kazanımın kolay/orta/zor soru sayıları görünür.
2. Tüm kazanımları seç, 3 kolay / 3 orta / 2 zor, tohumu boş bırak → **Sınavı oluştur**.
3. Sınav kâğıdı: sorular kolaydan zora, toplam 100 puan; üstte zorluk ve kazanım dağılımı, tohum değeri.
   **Cevap anahtarını göster** → doğru şıklar yeşil.
4. Aynı ayarlarla, **az önceki tohumu yazarak** tekrar oluştur → **aynı sorular, aynı sıra** (tohumun anlamı).
5. Zor = 5 iste → "yeterli zor soru yok: istenen 5, bankada …" hatası (kenar durum).
6. Soru Bankası'na dön: sınavdaki soruların yanında "1 sınavda" yazar, silinemez.

## 4. Kapanış (30 sn)
Mimariyi anlat: Controller → Service → DbContext; algoritma `SoruSecici` sınıfında ve veritabanından bağımsız.

---

# Demo Senaryosu — v0.2.0 (9–10. Hafta)

Süre: yaklaşık 6 dakika. Hazırlık: öğretmen hesabıyla bir sınav oluştur (en az 1 açık uçlu soru içersin,
örn. Fizik/Türkçe kazanımları + "Soru türü: Hepsi"). İki tarayıcı penceresi aç (biri gizli pencere).

## 1. PDF dışa aktarma (1 dk)
1. `ogretmen@ornek.com` → **Sınavlar → Görüntüle → PDF indir.** Başlık, ad-soyad alanı, sayfa numarası, Türkçe karakterler.
2. **PDF (cevap anahtarlı)** → son sayfada cevap anahtarı tablosu.

## 2. Sınav uygulama (2 dk)
1. Gizli pencerede `ogrenci1@ornek.com` → menüde **Sınavlarım** → **Sınava başla** (onay sorusu).
2. Üstte sayaç ve kalan süre. Birkaç soruyu cevapla, sayfayı **yenile** → cevaplar duruyor (taslak).
3. Açık uçlu soruya cevap yaz, bir soruyu boş bırak → **Teslim et** → "boş sorular var" uyarısı → onayla.
4. Sonuç sayfası: çoktan seçmelilerin puanı hazır, açık uçlu "Değerlendiriliyor". Tarayıcı **geri** → tekrar teslim edilemez.

## 3. AI ön değerlendirme ve öğretmen onayı (2,5 dk)
1. Öğretmen penceresi → **Değerlendirme** → onay bekleyen cevap → **İncele**.
2. Anahtar noktalar ✅/❌, AI önerisi, geri bildirim, kaynak (LLM / anahtar kelime), varsa uyarı.
3. Puanı değiştir, not yaz → **Onayla** → öğrenci penceresini yenile → puan kesinleşti, öğretmen notu görünüyor.
4. **AI kullanım günlüğü** → gönderilen istem ve gelen yanıt (API anahtarı yoksa: "anahtar tanımlı değil" uyarısı).
5. *(Hatalı çıktı yönetimi)* User Secrets'taki anahtarı bilerek boz → yeni bir teslim → uygulama çökmez,
   "servise ulaşılamadı" uyarısıyla anahtar kelime önerisi gelir; günlükte "Hata" kaydı.

## 4. Kapanış (30 sn)
Sınavlar → **Sonuçlar**: öğrenci listesi, durumlar, kesinleşenlerin ortalaması.

---

# Demo Senaryosu — v1.0.0 (Final, 15. Hafta)

Süre: yaklaşık 8–10 dakika. Sistemin **tamamı uçtan uca, çalışır hâlde** gösterilir.

**Hazırlık (sunumdan önce):**
- `appsettings.Development.json` → `"OrnekSonuclariEkle": true` (varsayılan). Uygulama bir kez açılmış olsun:
  "Örnek Sınav (sentetik veri)" 12 öğrencinin sonuçlarıyla hazır olur (3'ünün açık uçlu cevabı onay bekler).
- İki tarayıcı penceresi: normal (öğretmen) ve gizli (öğrenci).
- Yapay zekâ anahtarı varsa User Secrets'ta; yoksa "anahtar kelime / kural" yöntemleri gösterilir (sorun değil).
- Test Gezgini'nde testler bir kez çalıştırılmış olsun (yeşil ekran).

## 1. Giriş ve roller (45 sn)
`ogretmen@ornek.com` ile giriş → menü: Kazanımlar, Soru Bankası, **Zorluk Analizi**, Sınavlar, Değerlendirme, **Raporlar**.
Öğrenci olarak girince sadece "Sınavlarım" görünür; `/Rapor` adresi elle yazılırsa **403** sayfası.

## 2. Soru bankası → otomatik sınav (1,5 dk)
Soru Bankası'nda kazanım filtresi → **Sınavlar → Otomatik sınav oluştur** (tüm kazanımlar, 3/3/2, Hepsi) →
sınav kâğıdı (kolaydan zora, 100 puan) → **PDF indir** (Türkçe karakterler).

## 3. Öğrenci sınava girer (1,5 dk)
Gizli pencere: `ogrenci1@ornek.com` → **Sınavlarım → Sınava başla** → sayaç, cevapla, açık uçluya cevap yaz →
**Teslim** → sonuç: çoktan seçmeliler puanlı, açık uçlu "değerlendiriliyor".

## 4. AI ön değerlendirme ve toplu onay (2 dk)
Öğretmen: **Değerlendirme → Toplu değerlendirme** → "Örnek Sınav" ve az önceki sınav; aynı soruya verilen cevaplar alt alta,
puan kutularında AI önerisi. Bir puanı değiştir → **Seçilenleri onayla**. (Bir cevabı **İncele** ile tek tek de göster:
anahtar noktalar ✅/❌, uyarı, geri bildirim.) Öğrenci penceresini yenile → puan kesinleşti.

## 5. Kazanım raporu (1,5 dk)
**Raporlar → Örnek Sınav → Kazanım raporu:** çubuk grafik (eşikler), kazanım tablosu, öğrenci × kazanım renkli tablo,
öneri metni (varsa **Yapay zekâ ile özet üret**). **Excel (CSV)** ve **PDF** indir. Bir öğrencinin **Kazanım** raporu:
sınıf ortalaması çizgisiyle karşılaştırma.

## 6. Zorluk analizi → bankaya yansıma (1 dk)
**Zorluk Analizi → Analizi çalıştır:** örnek sınavdaki sorular için p ve r (veri rozeti); sarı satırlar = tahmin farklı.
**Veriye dayalı tahminleri bankaya uygula** → Soru Bankası'nda zorluk değişti → bundan sonraki sınavlar buna göre dengelenir.

## 7. Kalite (1 dk)
Test Gezgini: 93 test. `docs/hata-listesi.md`'den bir hatayı (H2 – süre) anlat. AI kullanım günlüğü.

## 8. Kapanış (30 sn)
Mimari şema (README) + "AI nerede, neden, nasıl kontrol altında" tablosu + yeniden yapsam neyi farklı yapardım.
