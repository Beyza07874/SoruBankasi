# Kurulum Yönergesi (14. Hafta)

Bu yönerge, projeyi **hiç kurulmamış temiz bir bilgisayarda** çalıştırmak için gereken adımları anlatır.
Kontrol: "README ile proje kurulabiliyor" kriteri bu dosyayla sağlanır.

## 1. Gereksinimler

| Yazılım | Sürüm | Not |
|---|---|---|
| Windows | 10 / 11 | LocalDB sadece Windows'ta çalışır |
| Visual Studio | 2022 (17.14+) veya 2026 | Kurulumda **"ASP.NET ve web geliştirme"** iş yükü seçilmeli |
| .NET SDK | 10.0 | Visual Studio ile birlikte gelir. Kontrol: `dotnet --version` |
| SQL Server LocalDB | 2019+ | Visual Studio ile birlikte gelir. Kontrol: `sqllocaldb info` |
| Git | herhangi | Depoyu indirmek için |

## 2. Projeyi indir

```
git clone <depo-adresi>
```

veya GitHub'dan **Code → Download ZIP**. Klasör yolunda sorun olmaması için kısa bir yere (ör. `C:\Projeler`) çıkarın.

## 3. Aç ve derle

1. `Kazanım Bazlı Soru Bankası ve Otomotik Sınav.slnx` dosyasına çift tıklayın.
2. **Derle → Çözümü Derle** (Ctrl + Shift + B). NuGet paketleri (EF Core, BCrypt, QuestPDF, xUnit) otomatik iner.

## 4. Veritabanı

Bağlantı dizesi `appsettings.json` → `ConnectionStrings:DefaultConnection` (varsayılan: LocalDB, `SoruBankasiDb`).

**Veri modeli 9–12. haftalarda değişti.** Bir kereliğine yeni migration ekleyin:
**Araçlar → NuGet Paket Yöneticisi → Paket Yöneticisi Konsolu**

```
Add-Migration Hafta9_12 -Project SoruBankasi.Data -StartupProject "Kazanım Bazlı Soru Bankası ve Otomotik Sınav"
```

Oluşan dosyada şunlar olmalı (başka bir tabloyu **silen** satır görürseniz durun):

- `Sonuclar`: `BaslangicTarihi`, `TeslimTarihi`, `Durum` sütunları
- `Cevaplar`: `AiKuralPuani`, `AiGeriBildirim`, `AiKarsilananNoktalar`, `AiKaynak`, `AiUyari`, `AiTarihi`,
  `OgretmenOnayladi`, `OgretmenNotu`, `OnayTarihi`, `TopluOnay` sütunları; `VerilenCevap` en fazla 4000 karakter;
  `(SonucId, SoruId)` benzersiz indeksi
- `Sorular`: `GuclukIndeksi`, `AyirtEdicilikIndeksi`, `ZorlukVeriSayisi`, `TahminiZorluk`, `AiZorlukTahmini`,
  `ZorlukTahminKaynagi`, `ZorlukTahminGerekcesi`, `ZorlukTahminTarihi` sütunları
- Yeni tablo: `AiKullanimKayitlari`

Uygulama açılırken migration'ları **kendisi uygular** (`Program.cs` → `Database.Migrate()`), ayrıca `Update-Database`
çalıştırmanız gerekmez. Migration eklemeyi unutursanız uygulama açılışta bu komutu söyleyen bir hata mesajıyla durur.

## 5. (İsteğe bağlı) Yapay zekâ API anahtarı

Anahtar olmadan da her şey çalışır: açık uçlu cevaplar anahtar kelime eşleştirmesiyle, soru zorluğu kuralla tahmin edilir.

1. Ücretsiz Gemini anahtarı: <https://aistudio.google.com> → **Get API key**.
2. Web projesine sağ tık → **Kullanıcı Gizli Anahtarlarını Yönet** (Manage User Secrets) → açılan `secrets.json`:
   ```json
   { "YapayZeka:ApiAnahtari": "BURAYA_ANAHTAR" }
   ```

> ⚠️ Anahtarı **asla** `appsettings.json`'a yazmayın: o dosya Git deposuna gider ve anahtar herkese açılır.
> User Secrets dosyası proje klasörünün dışında (`%APPDATA%\Microsoft\UserSecrets`) durur, depoya girmez.

Başka bir servis (OpenAI, Groq…) kullanmak için `appsettings.json` → `YapayZeka:BaseUrl` ve `YapayZeka:Model` değiştirilir.

## 6. Çalıştır

**F5**. Tarayıcı açılır. İlk açılışta:

- Veritabanı boşsa örnek kullanıcılar, 4 kazanım ve 16 soru eklenir.
- Geliştirme ortamında (`appsettings.Development.json` → `"OrnekSonuclariEkle": true`) 12 sentetik öğrencinin girdiği
  **"Örnek Sınav (sentetik veri)"** eklenir. Böylece zorluk analizi, toplu değerlendirme ve raporlar boş görünmez.
  İstemiyorsanız bu ayarı `false` yapın.

| Rol | E-posta | Parola |
|---|---|---|
| Öğretmen | ogretmen@ornek.com | Deneme.1234 |
| Öğrenci | ogrenci1@ornek.com, ogrenci2@ornek.com | Deneme.1234 |
| Sentetik öğrenciler | ornek.ogrenci1@ornek.com … ornek.ogrenci12@ornek.com | Deneme.1234 |

`appsettings.json` → `OgretmenEpostalari` listesindeki hesaplar açılışta öğretmen yapılır (kendi hesabınızı ekleyebilirsiniz).

## 7. Testleri çalıştır

**Test → Test Gezgini → Tümünü Çalıştır.** Testler kendi bellek içi veritabanını kullanır, asıl veritabanınıza dokunmaz.
Ayrıntı: [test-raporu.md](test-raporu.md)

## 8. Sorun giderme

| Belirti | Sebep / çözüm |
|---|---|
| Açılışta *"Veri modelinde migration'ı eklenmemiş değişiklik var"* | 4. adımdaki `Add-Migration` komutunu çalıştırın |
| *"A network-related or instance-specific error"* | LocalDB çalışmıyor: komut satırında `sqllocaldb start MSSQLLocalDB` |
| *"Invalid column name …"* | Migration eklenmiş ama uygulanmamış: Paket Yöneticisi Konsolu'nda `Update-Database -Project SoruBankasi.Data -StartupProject "Kazanım Bazlı Soru Bankası ve Otomotik Sınav"` |
| `Add-Migration` tanınmıyor | Paket Yöneticisi Konsolu'nda **Varsayılan proje** = `SoruBankasi.Data` seçin; çözümü bir kez derleyin |
| Sınav oluştururken kazanım/soru yok | Sınav, giriş yapan öğretmenin **kendi** sorularından oluşur. `ogretmen@ornek.com` ile girin ya da soru ekleyin |
| PDF'te Türkçe harfler kutucuk | Windows'ta Arial fontu yüklü olmalı (varsayılan olarak yüklüdür) |
| AI önerisi hep "anahtar kelime" | API anahtarı tanımlı değil ya da hatalı. **Değerlendirme → AI kullanım günlüğü**'nde hata mesajını görün |
| Kök klasörde `WebProjesi`, `docs\Kazanım…` gibi eski kopyalar duruyor | Kök klasördeki `TEMIZLE.bat` dosyasını çalıştırın (eski dosyalar `_eski_dosyalar` klasörüne taşınır) |
