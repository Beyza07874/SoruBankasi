# Dağıtım Hazırlığı (14. Hafta)

## 1. Dağıtım seçenekleri

| Seçenek | Ne zaman | Not |
|---|---|---|
| **Kendi bilgisayarında (Kestrel)** | Ders sunumu, demo | `dotnet run` veya yayımlanmış `.exe` |
| **Okul / şirket sunucusu (IIS)** | Kurum içinde kullanım | Windows Server + IIS + ASP.NET Core Hosting Bundle + SQL Server |
| **Bulut (Azure App Service)** | İnternetten erişim | Azure SQL veritabanı; ayarlar ortam değişkeniyle |
| Docker | İleride | LocalDB yerine SQL Server konteyneri gerekir |

## 2. Yayımlama (publish)

Visual Studio: web projesine sağ tık → **Yayımla** → **Klasör** → `Release`.
Komut satırı (çözüm klasöründe):

```
dotnet publish "Kazanım Bazlı Soru Bankası ve Otomotik Sınav" -c Release -o yayin
```

### Tek dosya `.exe` (hoca .exe isterse)

.NET kurulu olmayan bir Windows bilgisayarda çift tıklayarak çalışan sürüm:

```
dotnet publish "Kazanım Bazlı Soru Bankası ve Otomotik Sınav" -c Release -r win-x64 --self-contained true -p:UseAppHost=true -o yayin-exe
```

`yayin-exe` klasöründeki `Kazanım Bazlı Soru Bankası ve Otomotik Sınav.exe` çalıştırılır, tarayıcıda
`http://localhost:5000` açılır. `wwwroot`, `appsettings.json` dosyaları ve klasör yapısı **exe'nin yanında kalmalıdır**
(klasörün tamamı zip'lenip teslim edilir). Hedef bilgisayarda SQL Server LocalDB yine gereklidir.

## 3. Ortam değişkenleri ve gizli bilgiler

Gizli bilgi (veritabanı parolası, API anahtarı) **depoya girmez**. Sunucuda ortam değişkeni olarak verilir.
ASP.NET Core'da `:` yerine `__` (iki alt çizgi) yazılır:

| Ortam değişkeni | Örnek |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | `Server=SUNUCU;Database=SoruBankasiDb;User Id=...;Password=...;TrustServerCertificate=True` |
| `YapayZeka__ApiAnahtari` | *(anahtar)* |
| `ASPNETCORE_URLS` | `http://0.0.0.0:5000` |

Windows'ta (PowerShell, sadece o pencere için):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:YapayZeka__ApiAnahtari = "ANAHTAR"
.\"Kazanım Bazlı Soru Bankası ve Otomotik Sınav.exe"
```

**Neden ortam değişkeni?** Aynı kod her ortamda (geliştirme, test, canlı) değişmeden çalışır; sadece ayar değişir.
Gizli bilgi kodla birlikte paylaşılmaz, sunucuya erişimi olan kişiler dışında kimse göremez (12-Factor App ilkesi).

## 4. Canlıya çıkmadan önce kontrol listesi

- [ ] `appsettings.json`'da gizli bilgi **yok** (anahtar User Secrets / ortam değişkeninde) — `git grep -i "apianahtari"` ile kontrol
- [ ] `ASPNETCORE_ENVIRONMENT=Production` → ayrıntılı hata sayfası kapalı, `/Home/Error` gösterilir, HSTS açık
- [ ] `OrnekSonuclariEkle` **kapalı** (sadece `appsettings.Development.json`'da açık)
- [ ] Örnek hesapların (`ogretmen@ornek.com` vb.) parolaları değiştirildi veya hesaplar silindi
- [ ] Migration'lar eklendi; uygulama açılışta veritabanını günceller
- [ ] HTTPS sertifikası (IIS / Azure otomatik)
- [ ] Bütün testler geçiyor (Test Gezgini)
- [ ] Demo senaryosu baştan sona denendi (regresyon kontrolü)
- [ ] Sürüm etiketi atıldı: `git tag v1.0.0` ve `git push --tags`

## 5. Dağıtımda karşılaşılabilecek sorunlar

| Sorun | Sebep | Çözüm |
|---|---|---|
| Sunucuda veritabanına bağlanamıyor | LocalDB sadece geliştirme içindir, sunucuda yoktur | Gerçek SQL Server + `ConnectionStrings__DefaultConnection` |
| Migration hatası / eksik sütun | Kodda migration eklenmemiş | `Add-Migration` ile ekleyip yeniden yayımla |
| 500.30 "ASP.NET Core app failed to start" (IIS) | Hosting Bundle yok veya başlangıçta istisna | Hosting Bundle'ı kur; `stdoutLogEnabled="true"` ile günlüğü oku |
| AI önerileri çalışmıyor | Ortam değişkeni adı yanlış (`:` yerine `__`) veya sunucunun internete çıkışı kapalı | Değişkeni düzelt; uygulama zaten anahtar kelime yöntemine düşer |
| PDF'te Türkçe harf bozuk | Sunucuda Arial fontu yok (Linux) | Windows sunucu kullan veya fontu yükle |
| Oturum her yeniden başlatmada düşüyor | Veri koruma (Data Protection) anahtarları kalıcı değil | Birden çok sunucuda anahtarları ortak bir yerde sakla |
| Saat farkı (sınav süresi yanlış) | Sunucu saat dilimi farklı | Sunucu saat dilimini `Europe/Istanbul` yap (uygulama yerel saat kullanıyor) |
