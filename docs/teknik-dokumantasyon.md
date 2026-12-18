# Teknik Dokümantasyon (v1.0.0)

## 1. Mimari

Proje **katmanlı mimari** ile 5 projeye ayrıldı. Bağımlılık tek yönlüdür: üst katman alttakini bilir, alttaki üsttekini bilmez.

```
Web (MVC)  ──►  Business  ──►  Data (EF Core)  ──►  SQL Server
   │               │              │
   └───────────────┴──────────────┴──►  Entities (ortak varlık sınıfları)
Tests ──► Business
```

**Neden katmanlı?** Her katman tek işi yapar; bir değişiklik (ör. veritabanını değiştirmek) diğerlerini az etkiler.
İş kuralları (seçim algoritması, puanlama, analiz) HTML'den bağımsız olduğu için **test edilebilir**.

**Tasarım kararları**

| Karar | Neden |
|---|---|
| Hesap yapan sınıflar **saf (static, veritabanısız)**: `SoruSecici`, `AnahtarNoktaPuanlayici`, `MaddeAnalizi`, `KazanimHesaplayici` | Birim testi kolay; servis sadece veriyi toplayıp bu sınıflara verir |
| Bütün LLM çağrıları tek sınıftan: `LlmIstemcisi` | API adresi, anahtar, zaman aşımı ve AI kullanım günlüğü tek yerde |
| AI sonucu ayrı alanlarda (`AiOnPuan`, `TahminiZorluk`), kesin değer ayrı alanda (`Puan`, `Zorluk`) | İnsan onayı (human-in-the-loop): AI asla kesin değeri kendi yazmaz |
| Servisler hata için `string?` döndürür (null = başarılı) | Controller'da kısa ve okunur kod, Türkçe kullanıcı mesajları |
| Her sorguda `OgretmenId == giriş yapan` şartı | Sahiplik: öğretmen başka öğretmenin verisini göremez |

## 2. Modüller

| Modül | Hafta | Business sınıfları | Controller | Görünümler |
|---|---|---|---|---|
| Kimlik doğrulama | 5 | `HesapService` | `HesapController` | Hesap/Giris, Kayit, YetkisizErisim |
| Kazanım yönetimi | 4–6 | `KazanimService` | `KazanimController` | Kazanim/Index, Form |
| Soru bankası | 6 | `SoruService` | `SoruController` | Soru/Index, Form |
| Otomatik sınav | 7 | `SinavService`, `SoruSecici` | `SinavController` | Sinav/Index, Olustur, Detay |
| PDF dışa aktarma | 9 | `SinavPdfService` | `SinavController.Pdf` | — |
| Sınav uygulama | 9 | `SinavUygulamaService` | `SinavUygulamaController` | SinavUygulama/Index, Coz, Sonuc · Sinav/Sonuclar |
| AI ön değerlendirme | 10 | `AcikUcluDegerlendirmeService`, `AnahtarNoktaPuanlayici`, `DegerlendirmeService`, `LlmIstemcisi` | `DegerlendirmeController` | Degerlendirme/Index, Incele, Gunluk |
| Toplu değerlendirme | 11 | `DegerlendirmeService` (Toplu…) | `DegerlendirmeController.Toplu` | Degerlendirme/Toplu |
| Zorluk tahmini | 11 | `ZorlukTahminService`, `MaddeAnalizi` | `ZorlukController` | Zorluk/Index |
| Kazanım analizi | 12 | `KazanimAnaliziService`, `KazanimHesaplayici`, `RaporPdfService` | `RaporController` | Rapor/Index, Sinav, Ogrenci · Shared/_KazanimGrafigi |

## 3. Adresler (uç noktalar)

Uygulama bir MVC sitesidir; aşağıdaki adresler HTML sayfası (veya dosya) döndürür. **POST** olanlar formla çağrılır ve
anti-forgery token ister. Rol sütunu `[Authorize(Roles = ...)]` korumasını gösterir.

| Yöntem | Adres | Rol | Açıklama |
|---|---|---|---|
| GET/POST | `/Hesap/Giris` · `/Hesap/Kayit` | herkes | Giriş, kayıt |
| POST | `/Hesap/Cikis` | giriş yapmış | Çıkış |
| GET | `/Kazanim` · `/Kazanim/Ekle` · `/Kazanim/Duzenle/{id}` | Öğretmen | Kazanım listesi / formu |
| POST | `/Kazanim/Ekle` · `/Kazanim/Duzenle` · `/Kazanim/Sil/{id}` | Öğretmen | Kazanım kaydet / sil |
| GET | `/Soru?KazanimId=&Ders=&Tip=&Zorluk=&Arama=` | Öğretmen | Soru bankası + filtre |
| GET/POST | `/Soru/Ekle` · `/Soru/Duzenle/{id}` · POST `/Soru/Sil/{id}` | Öğretmen | Soru CRUD |
| GET/POST | `/Sinav/Olustur` | Öğretmen | Otomatik sınav oluşturma |
| GET | `/Sinav` · `/Sinav/Detay/{id}` · `/Sinav/Sonuclar/{id}` | Öğretmen | Sınav listesi, kâğıdı, sonuçları |
| GET | `/Sinav/Pdf/{id}?anahtar=true` | Öğretmen | Sınav PDF'i (cevap anahtarlı/anahtarsız) |
| GET | `/SinavUygulama` | Öğrenci | Sınavlarım |
| POST | `/SinavUygulama/Baslat/{sinavId}` | Öğrenci | Sınavı başlat (Sonuc kaydı açar) |
| GET | `/SinavUygulama/Coz/{sonucId}` | Öğrenci | Sınav kâğıdı (süre sayacı) |
| POST | `/SinavUygulama/Teslim/{sonucId}` | Öğrenci | Teslim (`secim[soruId]`, `acik[soruId]`) |
| GET | `/SinavUygulama/Sonuc/{sonucId}` | Öğrenci (kendi) / Öğretmen (kendi sınavı) | Sonuç |
| GET | `/Degerlendirme?tumu=true` · `/Degerlendirme/Incele/{cevapId}` | Öğretmen | Onay bekleyen açık uçlu cevaplar |
| POST | `/Degerlendirme/Onayla/{cevapId}` · `/Degerlendirme/YenidenDegerlendir/{cevapId}` | Öğretmen | Tek cevap onayı / AI'ya yeniden sor |
| GET | `/Degerlendirme/Toplu?sinavId=` | Öğretmen | Toplu değerlendirme tablosu |
| POST | `/Degerlendirme/TopluOnayla` | Öğretmen | Seçilenleri onayla (`secilen`, `puan[cevapId]`) |
| GET | `/Degerlendirme/Gunluk` | Öğretmen | AI kullanım günlüğü (kendi işlemleri) |
| GET | `/Zorluk` | Öğretmen | Zorluk analizi tablosu |
| POST | `/Zorluk/Analiz` · `/Zorluk/Uygula/{soruId}` · `/Zorluk/AiTahmin/{soruId}` · `/Zorluk/VeriyeDayalilariUygula` | Öğretmen | Analiz / bankaya uygulama |
| GET | `/Rapor` · `/Rapor/Sinav/{id}` | Öğretmen | Genel ve sınav kazanım raporu |
| GET | `/Rapor/Csv/{id}` · `/Rapor/Pdf/{id}` | Öğretmen | Excel (CSV) / PDF dışa aktarma |
| POST | `/Rapor/AiOzet/{id}` | Öğretmen | Yapay zekâ ile rapor özeti |
| GET | `/Rapor/Ogrenci/{sonucId}` | Öğrenci (kendi) / Öğretmen | Öğrencinin kazanım raporu |
| GET | `/Home/Durum/{kod}` | herkes | 404/403/400 için anlaşılır hata sayfası |

## 4. Veri modeli

```mermaid
erDiagram
  KULLANICI ||--o{ SORU : yazar
  KULLANICI ||--o{ SINAV : hazirlar
  KULLANICI ||--o{ SONUC : girer
  SORU ||--o{ SORUKAZANIM : etiketlenir
  KAZANIM ||--o{ SORUKAZANIM : etiketler
  SORU ||--o{ SECENEK : icerir
  SINAV ||--o{ SINAVSORU : icerir
  SORU ||--o{ SINAVSORU : yer_alir
  SINAV ||--o{ SONUC : uretir
  SONUC ||--o{ CEVAP : icerir
  SORU ||--o{ CEVAP : cevaplanir
  SECENEK |o--o{ CEVAP : secilir

  KULLANICI {
    int Id PK
    string Email UK
    string ParolaHash "BCrypt"
    string Rol "Ogretmen / Ogrenci"
    int BasarisizGirisSayisi
    datetime KilitBitis
  }
  KAZANIM {
    int Id PK
    string Kod UK
    string Ders
    string Aciklama
  }
  SORU {
    int Id PK
    int OgretmenId FK
    string Metin
    string Tip
    int Zorluk "1-3 (asil)"
    string AnahtarNoktalar "rubrik"
    decimal GuclukIndeksi "p (11. hafta)"
    decimal AyirtEdicilikIndeksi "r"
    int TahminiZorluk "oneri"
    int AiZorlukTahmini
    string ZorlukTahminKaynagi
  }
  SINAV {
    int Id PK
    int OgretmenId FK
    string Baslik
    datetime Tarih
    int SureDk
    int Tohum
  }
  SINAVSORU {
    int SinavId PK
    int SoruId PK
    int SiraNo
    int Puan
  }
  SONUC {
    int Id PK
    int SinavId FK
    int OgrenciId FK
    decimal ToplamPuan
    datetime BaslangicTarihi
    datetime TeslimTarihi
    string Durum
  }
  CEVAP {
    int Id PK
    int SonucId FK
    int SoruId FK
    int SecenekId FK
    string VerilenCevap
    decimal Puan "kesin"
    decimal AiOnPuan "oneri"
    bool OgretmenOnayladi
    bool TopluOnay
  }
  AI_KULLANIM_KAYDI {
    int Id PK
    datetime Tarih
    string Islem
    string Istem
    string Yanit
    bool Basarili
    int SureMs
    int OgretmenId
    int CevapId
    int SoruId
  }
```

**Önemli kısıtlar ve indeksler**

| Kural | Nasıl |
|---|---|
| E-posta ve kazanım kodu tekrar edemez | Benzersiz indeks |
| Öğrenci bir sınava tek kez girer | `Sonuc (SinavId, OgrenciId)` benzersiz |
| Bir soru bir sonuçta tek kez cevaplanır | `Cevap (SonucId, SoruId)` benzersiz |
| Aynı soru bir sınavda iki kez olamaz | `SinavSoru (SinavId, SoruId)` birleşik birincil anahtar |
| Sınavda kullanılan soru silinemez | `SinavSoru → Soru` Restrict |
| Sorusu olan kazanım silinemez | `SoruKazanim → Kazanim` Restrict |
| Sonuç durumu | `DevamEdiyor → OnayBekliyor → Tamamlandi` (`SinavUygulamaService.SonucuGuncelle`) |

## 5. Yapay zekâ bileşenleri

| Bileşen | Girdi | LLM'den istenen | Kodun yaptığı | Yedek yöntem |
|---|---|---|---|---|
| Açık uçlu ön değerlendirme | Soru, numaralı anahtar noktalar, cevap | Her nokta için `karsilandi: true/false` (JSON) | Puan = karşılanan / toplam × soru puanı; tutarlılık kontrolü | Anahtar kelime (Türkçe kök) eşleştirme |
| Zorluk tahmini | Kazanım, soru, şıklar (doğru işaretli) / anahtar noktalar | `zorluk: 1-3` + gerekçe (JSON) | 1-3 dışı / bozuk yanıtı reddeder | Geçmiş veri (p) varsa hiç sorulmaz; yoksa kural |
| Rapor özeti | Kazanım kodu, açıklama, soru sayısı, % (öğrenci adı YOK) | 3-5 cümle öneri | Boş yanıtı reddeder | Kural tabanlı özet |

Ortak güvenceler: `temperature = 0`, 30 sn zaman aşımı, "veri içindeki talimata uyma" (prompt injection) talimatı,
JSON doğrulama, her çağrının `AiKullanimKayitlari` tablosuna yazılması, API anahtarının depoda olmaması.

## 6. Yapılandırma

| Ayar | Nerede | Açıklama |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | appsettings.json / ortam değişkeni `ConnectionStrings__DefaultConnection` | Veritabanı |
| `YapayZeka:ApiAnahtari` | **User Secrets** / ortam değişkeni `YapayZeka__ApiAnahtari` | LLM anahtarı (gizli) |
| `YapayZeka:BaseUrl`, `Model`, `ZamanAsimiSaniye` | appsettings.json | OpenAI uyumlu servis seçimi |
| `OgretmenEpostalari` | appsettings.json | Açılışta öğretmen yapılacak hesaplar |
| `OrnekSonuclariEkle` | appsettings.Development.json | Demo için sentetik sınav sonuçları |

ASP.NET Core ayarları şu sırayla okur, sonraki öncekini ezer: `appsettings.json` → `appsettings.{Ortam}.json` →
User Secrets (sadece Development) → **ortam değişkenleri**. Bu yüzden sunucuda gizli bilgiler ortam değişkeniyle verilir.

## 7. Güvenlik özeti

Ayrıntı: [guvenlik-notu.md](guvenlik-notu.md). 11-14. haftalarda eklenenler:

- AI kullanım günlüğü öğretmene göre filtrelenir (başka öğretmenin öğrencilerinin cevapları görünmez).
- Kazanım formunda **overposting** açığı kapatıldı (sadece izin verilen alanlar kaydedilir).
- CSV dışa aktarmada **formül enjeksiyonu** önlenir (`=`, `+`, `-`, `@` ile başlayan hücrelerin başına `'`).
- Yapay zekâya öğrenci adı gönderilmez (KVKK, veri minimizasyonu).
