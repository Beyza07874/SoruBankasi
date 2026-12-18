# Kazanım Bazlı Soru Bankası ve Otomatik Sınav

Öğretmenlerin kazanımlara göre etiketlenmiş sorulardan **dengeli sınavları otomatik oluşturmasını**, öğrencilerin bu
sınavlara **çevrim içi girmesini**, açık uçlu cevapların **yapay zekâ desteğiyle ön değerlendirilmesini** ve sonuçların
**kazanım bazında raporlanmasını** sağlayan web uygulaması.

> Bingöl Üniversitesi · Bilgisayar Programcılığı · Bilgisayar Uygulamaları I — Proje P02 (Orta-İleri)
> **Geliştirici:** Beyza Genç · **Sürüm:** v1.0.0

## Problem ve amaç

Öğretmenler kazanımlara göre dengelenmiş sınav hazırlamakta ve açık uçlu cevapları hızlı değerlendirmekte zorlanıyor.
Bu sistem kazanım etiketli bir soru bankasından otomatik sınav üretir, sınavı uygular, ön değerlendirmeyi yapay zekâya
yaptırır (**son kararı öğretmen verir**) ve hangi kazanımın kazanılıp hangisinin kazanılamadığını raporlar.

## Özellikler (haftalara göre)

✅ = tamamlandı

| Hafta | Modül | Durum |
|---|---|---|
| 3 | Kurulum, katmanlı mimari, ER diyagramı, GitHub deposu | ✅ |
| 4 | Veritabanı (migration, ilişkiler, kısıtlar, indeksler, örnek veri), CRUD veri erişimi | ✅ |
| 5 | Kullanıcı yönetimi: kayıt/giriş, BCrypt parola hash, cookie oturum, öğretmen/öğrenci rolleri, hesap kilidi | ✅ |
| 6 | Kazanım etiketli soru bankası: soru CRUD, çoktan seçmeli / açık uçlu, N-N etiketleme, zorluk, filtreleme | ✅ |
| 7 | Otomatik sınav oluşturucu: kazanım/zorluk dengeli rastgele seçim, tohum (seed), tekrar önleme | ✅ |
| 8 | **Vize – ara sürüm v0.1.0**: uçtan uca entegrasyon, demo, ilerleme raporu | ✅ |
| 9 | Harici API: sınavı **PDF** olarak dışa aktarma (QuestPDF) + **sınav uygulama** (süre, teslim, cevap kaydı) | ✅ |
| 10 | Yapay zekâ bileşeni: açık uçlu cevapları **anahtar noktalara (rubrik) göre ön değerlendirme** + öğretmen onayı | ✅ |
| 11 | **AI soru zorluk tahmini** (madde analizi: güçlük/ayırt edicilik) + **yarı otomatik (toplu) değerlendirme** | ✅ |
| 12 | **Sonuç ve kazanım analizi**: kazanım bazlı başarı, sınıf/öğrenci raporu, grafik, **Excel (CSV) / PDF** dışa aktarma | ✅ |
| 13 | **Test ve hata ayıklama**: xUnit birim + entegrasyon testleri, test raporu, düzeltilen hata listesi | ✅ |
| 14 | **Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı** | ✅ |
| 15 | **Final sürüm v1.0.0**: son entegrasyon, uçtan uca doğrulama, sunum ve demo | ✅ |

## Teknolojiler

| Katman | Teknoloji |
|---|---|
| Web arayüzü | ASP.NET Core MVC (.NET 10) — Controller + Razor View + Bootstrap 5 |
| Veri erişimi | Entity Framework Core 10 (Code First + Migration) |
| Veritabanı | SQL Server (LocalDB) |
| Güvenlik | BCrypt parola hash · cookie oturum · rol tabanlı erişim · hesap kilidi · anti-forgery |
| PDF | QuestPDF (Community lisansı) |
| Yapay zekâ | OpenAI uyumlu LLM API (varsayılan: Google Gemini) — anahtar yoksa kural tabanlı yedek yöntem |
| Test | xUnit · EF Core SQLite (bellek içi) |

## Hızlı başlangıç

Gereksinimler: Windows 10/11 · Visual Studio 2022 (17.14+) veya 2026 · .NET 10 SDK · SQL Server LocalDB

1. `Kazanım Bazlı Soru Bankası ve Otomotik Sınav.slnx` dosyasını Visual Studio ile açın.
2. **Araçlar → NuGet Paket Yöneticisi → Paket Yöneticisi Konsolu**'nda (bir kerelik, model değiştiği için):
   ```
   Add-Migration Hafta9_12 -Project SoruBankasi.Data -StartupProject "Kazanım Bazlı Soru Bankası ve Otomotik Sınav"
   ```
3. **F5**. Veritabanı açılışta otomatik güncellenir, boşsa örnek veri eklenir.
4. Örnek hesaplar (uydurma veri, KVKK'ya uygun):

   | Rol | E-posta | Parola |
   |---|---|---|
   | Öğretmen | ogretmen@ornek.com | Deneme.1234 |
   | Öğrenci | ogrenci1@ornek.com | Deneme.1234 |

Ayrıntılı kurulum, yapay zekâ anahtarı ve sorun giderme: **[docs/kurulum.md](docs/kurulum.md)**

## Mimari (katmanlı)

```mermaid
flowchart TD
  U[Tarayıcı] --> W[Web katmanı<br/>Controller + Razor View]
  W --> B[SoruBankasi.Business<br/>iş kuralları, algoritmalar, AI, PDF]
  B --> D[SoruBankasi.Data<br/>EF Core DbContext, migration, örnek veri]
  D --> DB[(SQL Server)]
  B --> LLM[[LLM API<br/>isteğe bağlı]]
  E[SoruBankasi.Entities<br/>varlık sınıfları] -.-> W & B & D
  T[SoruBankasi.Tests<br/>xUnit] -.-> B
```

| Katman | Ne yapar | Ne yapmaz |
|---|---|---|
| **Web** | İstekleri alır, formları gösterir, oturumu açar, rolü kontrol eder | İş kuralı içermez, veritabanına doğrudan gitmez |
| **Business** | Doğrulama, sahiplik, sınav seçimi, puanlama, AI çağrıları, madde/kazanım analizi, PDF/CSV | HTML bilgisi içermez |
| **Data** | Tablolar, ilişkiler, kısıtlar, indeksler, örnek veri | Karar / kural içermez |
| **Entities** | Sadece veri sınıfları; bütün katmanlar ortak kullanır | Hiçbir katmana bağımlı değildir |

Modüllerin, adreslerin (route) ve veri modelinin ayrıntısı: **[docs/teknik-dokumantasyon.md](docs/teknik-dokumantasyon.md)**

## Yapay zekâ nerede, neden kullanılıyor?

| Yer | Ne yapar | Güvence |
|---|---|---|
| Açık uçlu ön değerlendirme (10. hafta) | Cevabın hangi anahtar noktaları karşıladığını söyler; **puanı kod hesaplar** | Sadece öneri; öğretmen onaylamadan nota yansımaz. İkinci yöntemle (anahtar kelime) tutarlılık kontrolü |
| Soru zorluk tahmini (11. hafta) | Yeterli öğrenci verisi yokken sorunun zorluğunu tahmin eder | Veri biriktikçe yerini **güçlük indeksine (p)** bırakır; isabet oranı ölçülür |
| Rapor özeti (12. hafta) | Kazanım yüzdelerinden öğretmene öneri metni yazar | Sadece toplu sayılar gönderilir, **öğrenci adı gönderilmez** |

API anahtarı yoksa veya servis hata verirse uygulama **çökmez**: kural tabanlı yedek yöntemler devreye girer.
Her LLM çağrısı **AI kullanım günlüğüne** (istem, yanıt, süre, hata) kaydedilir.

## Testler

```
Visual Studio → Test → Test Gezgini → Tümünü Çalıştır
```

93 test: birim testleri (seçim algoritması, rubrik puanlama, madde analizi, kazanım hesabı, AI yanıtı çözümleme, CSV)
ve gerçek bir SQLite veritabanında uçtan uca entegrasyon testleri. Ayrıntı: **[docs/test-raporu.md](docs/test-raporu.md)**

## Klasör yapısı

```
├── Kazanım Bazlı Soru Bankası ve Otomotik Sınav.slnx
├── Kazanım Bazlı Soru Bankası ve Otomotik Sınav/   # Web katmanı
│   ├── Controllers/   # Hesap, Kazanim, Soru, Sinav, SinavUygulama, Degerlendirme, Zorluk, Rapor, Home
│   ├── Models/        # Form modelleri ve yardımcılar
│   ├── Views/         # Razor sayfaları (+ Shared/_KazanimGrafigi)
│   └── Program.cs     # Servis kaydı, oturum ayarları, başlangıç
├── SoruBankasi.Business/   # Servisler + saf (veritabanından bağımsız) hesap sınıfları
├── SoruBankasi.Data/       # AppDbContext, Migrations, DbSeeder
├── SoruBankasi.Entities/   # Varliklar.cs
├── SoruBankasi.Tests/      # xUnit testleri
├── docs/                   # Dokümanlar (aşağıda)
├── CHANGELOG.md            # Sürüm geçmişi
└── README.md
```

## Dokümanlar

| Doküman | Hafta |
|---|---|
| [Kurulum yönergesi](docs/kurulum.md) · [Dağıtım](docs/dagitim.md) | 14 |
| [Teknik dokümantasyon: mimari, modüller, adresler, veri modeli](docs/teknik-dokumantasyon.md) | 14 |
| [Güvenlik notu](docs/guvenlik-notu.md) | 5 |
| [Sınav seçim algoritması](docs/sinav-algoritmasi.md) | 7 |
| [Ara sürüm ilerleme raporu](docs/ilerleme-raporu-hafta8.md) | 8 |
| [PDF dışa aktarma ve AI ön değerlendirme](docs/pdf-ve-ai-degerlendirme.md) | 9–10 |
| [Zorluk tahmini ve kazanım analizi](docs/zorluk-ve-kazanim-analizi.md) | 11–12 |
| [Test raporu](docs/test-raporu.md) · [Düzeltilen hata listesi](docs/hata-listesi.md) | 13 |
| [Demo senaryosu](docs/demo-senaryosu.md) · [Sunum taslağı](docs/sunum-taslagi.md) | 8, 15 |
| [Sözlü sınav hazırlık notları (3–15. hafta)](docs/sozlu-hazirlik.md) | Hepsi |
| [AI kullanım günlüğü](docs/ai-kullanim-gunlugu.md) | Hepsi |

## Sürümler

| Sürüm | Hafta | İçerik |
|---|---|---|
| v0.1.0 | 8 | Ara sürüm: giriş/roller, kazanım yönetimi, soru bankası, otomatik sınav oluşturucu |
| v0.2.0 | 9–10 | Sınav uygulama, PDF dışa aktarma, AI ön değerlendirme + öğretmen onayı |
| v0.3.0 | 11–12 | AI zorluk tahmini, toplu değerlendirme, kazanım raporları, CSV/PDF rapor |
| **v1.0.0** | 13–15 | Testler, hata düzeltmeleri, arayüz iyileştirmeleri, dokümantasyon, dağıtım hazırlığı |

Ayrıntı: [CHANGELOG.md](CHANGELOG.md)
