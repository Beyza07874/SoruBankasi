# Düzeltilen Hata Listesi ve Bilinen Sınırlamalar (13. Hafta)

## 1. Düzeltilen hatalar

| # | Hata | Nerede | Etki | Nasıl bulundu | Düzeltme |
|---|---|---|---|---|---|
| H1 | 9–10. hafta kodu ana projeye değil `docs` klasörünün içine kopyalanmıştı; ayrıca `WebProjesi` klasöründe entegre edilmemiş ikinci bir deneme, `SoruBankasi.Entities` içinde kullanılmayan 5 sınıf ve `_EKLENECEK.txt` dosyaları vardı | Proje kökü | Çalışan uygulama hâlâ 8. haftadaydı; Sınavlarım, PDF, Değerlendirme yoktu | Klasör karşılaştırması | `docs` içindeki entegre sürüm köke taşındı, eskiler `TEMIZLE.bat` ile `_eski_dosyalar`'a alınıyor |
| H2 | Süre dolunca `alert()` açılıyor, öğrenci "Tamam"a basana kadar teslim bekliyordu | `Views/SinavUygulama/Coz.cshtml` | Öğrenci ekran başında değilse sınav geç teslim edilip haksız yere **"süre sonrası"** sayılıyordu | Kod incelemesi (süre akışı) | Mesaj sayfada gösteriliyor, teslim hemen yapılıyor (ayrıntı aşağıda) |
| H3 | Kazanım ekle/düzenle formdan gelen nesneyi doğrudan kaydediyordu (**overposting**) | `KazanimService.EkleAsync/GuncelleAsync` | Forma elle `SoruKazanimlar[0].SoruId=…` eklenerek başka öğretmenin sorusuna etiket bağlanabilirdi | Güvenlik incelemesi (OWASP: Broken Access Control) | Sadece Kod, Ders, Açıklama alanları kopyalanıyor; güncellemede kayıt veritabanından okunuyor |
| H4 | AI kullanım günlüğü bütün öğretmenlerin kayıtlarını gösteriyordu | `DegerlendirmeService.GunlukAsync` | Bir öğretmen başka öğretmenin öğrencilerinin cevaplarını (istem içinde) görebiliyordu | Sahiplik kontrolü gözden geçirme | Kayda `OgretmenId` eklendi, günlük öğretmene göre filtreleniyor (eski kayıtlar cevabın sınavından bulunuyor) |
| H5 | Dosya adı temizliği sadece işletim sisteminin listesine bakıyordu | `SinavController.DosyaAdi` | Linux sunucuda `:` `?` `*` gibi karakterler temizlenmiyor, indirilen dosya Windows'ta açılmıyordu | Dağıtım incelemesi (14. hafta) | `Models/DosyaAdi.Temizle`: Windows'un yasak karakterleri her ortamda temizleniyor; PDF ve CSV aynı yardımcıyı kullanıyor |
| H6 | Migration eklenmeden çalıştırınca anlaşılmaz bir EF Core hatası çıkıyordu | `Program.cs` | Kurulum yapan kişi ne yapacağını bilemiyordu | Kurulum adımlarının gözden geçirilmesi | Hata yakalanıp çalıştırılacak `Add-Migration` komutunu söyleyen mesaj veriliyor |
| H7 | 404 / 400 durumlarında boş beyaz sayfa | Bütün `NotFound()` dönüşleri | Kullanıcı ne olduğunu anlamıyordu | Kod incelemesi (`NotFound()` dönüşleri) | `UseStatusCodePagesWithReExecute` + `Home/Durum` sayfası |
| H8 | Soru düzenlenince eski zorluk tahmini soruda kalıyordu | `SoruService.GuncelleAsync` | Değişmiş soruya ait olmayan tahmin "uygula" ile bankaya yazılabilirdi | 11. hafta entegrasyonu sırasında | Düzenlemede tahmin alanları temizleniyor |
| H9 | README'deki 9–15. hafta başlıkları ders planıyla uyuşmuyordu (ör. 11 = analiz, 12 = PDF yazıyordu) | `README.md` | Sözlüde yanlış bilgi | Ders paketiyle karşılaştırma | Tablo ders planına göre düzeltildi |
| H10 | Test projesinin `.csproj` dosyasında XML yorumu içinde `--` vardı | `SoruBankasi.Tests.csproj` | Proje Visual Studio'da hiç açılmazdı (MSB4025) | Derleme | Yorum değiştirildi |
| H11 | Razor kod bloğu içinde gereksiz `@{` | `Views/Rapor/Ogrenci.cshtml` | Derleme hatası (RZ1010) | Derleme | Düz C# satırına çevrildi |

### Önlenen hata (henüz ortaya çıkmadan)

| # | Risk | Önlem |
|---|---|---|
| Ö1 | Grafikte çubuk genişliği `style="width:62,5%"` olurdu: Türkçe kültürde ondalık ayırıcı virgüldür, CSS sadece nokta kabul eder → bütün çubuklar boş görünürdü | `_KazanimGrafigi.cshtml`'de genişlik `CultureInfo.InvariantCulture` ile yazılıyor |
| Ö2 | Onay bekleyen cevap 0 sayılsaydı kazanım başarısı olduğundan düşük çıkardı (%100 yerine %33) | Bekleyen cevaplar hesaba katılmıyor, "eksik veri" olarak raporlanıyor (test: `OnayBekleyenCevap_HesabaGirmez_…`) |
| Ö3 | CSV'de `=` ile başlayan bir öğrenci adı / kazanım açıklaması Excel'de formül olarak çalışabilirdi | Başına `'` ekleniyor (test: `AlanKacisi`) |

## 2. Adım adım hata ayıklama raporu: H2 — "Süre sonrası" haksız işaretleme

**1. Belirti.** Sınav sonuçlarında bazı öğrenciler "süre sonrası" görünüyordu; oysa sayaç sıfırlanınca otomatik teslim
yapılması gerekiyordu.

**2. Yeniden üretme adımları.** Süresi 1 dakika olan bir sınav oluştur. Öğrenci olarak başlat, sayfayı açık bırakıp
4 dakika bekle. Eski kodda ekranda "Süre doldu" uyarı penceresi durur; "Tamam"a basınca teslim edilir ve sonuç
**"süre sonrası"** olur. *(Bu adımları eski sürümde kendin deneyip sonucu buraya yaz.)*

**3. Hipotez.** Teslim, süre bittiği anda değil uyarı kapatılınca yapılıyor.

**4. İnceleme.** `Coz.cshtml` içindeki zamanlayıcı:
```js
alert('Süre doldu. Cevaplarınız otomatik olarak teslim ediliyor.');
form.requestSubmit();
```
`alert()` **engelleyici (blocking)** bir pencere açar: kullanıcı kapatana kadar sonraki satır çalışmaz. Sunucu
(`SinavUygulamaService.TeslimEtAsync`) teslim zamanını "başlangıç + süre + 2 dk tolerans" ile karşılaştırdığı için
uyarı 2 dakikadan uzun açık kalırsa teslim geç sayılıyordu.

**5. Düzeltme.** `alert()` kaldırıldı. Sayfada gizli bir uyarı kutusu (`#sureDolduMesaji`) gösterilip form **hemen**
gönderiliyor.

**6. Doğrulama.** Aynı senaryoyu yeni sürümde tekrarla: süre bittiği saniye teslim edilmeli, sonuç "süre sonrası"
olmamalı. *(Sonucu buraya yaz.)* Sunucu tarafındaki tolerans kontrolü (gerçekten geç gönderilen formlar için)
değişmeden duruyor.

**7. Ders.** Tarayıcının engelleyici pencereleri (`alert`, `confirm`) zamanla ilgili akışlarda kullanılmamalı.

## 3. Bilinen sınırlamalar (kayıtlı, bu sürümde düzeltilmedi)

| # | Sınırlama | Neden bırakıldı / ileride |
|---|---|---|
| S1 | Öğrenciler bütün öğretmenlerin sınavlarını "Sınavlarım"da görür (sınıf/şube kavramı yok) | Proje kapsamı dışı; ileride "Sınıf" tablosu ve sınavı sınıfa atama |
| S2 | Sınav, tanımlanan tarihten önce de başlatılabilir | Demo kolaylığı için; ileride `Sinav.Tarih` ve bitiş zamanı kontrolü |
| S3 | Kazanımlar bütün öğretmenler için ortaktır | Müfredat kazanımları ortak olduğu için bilinçli tercih |
| S4 | Madde analizi en az 5 cevap ister; küçük sınıflarda tahmin AI'ya / kurala kalır | İstatistiksel güvenilirlik |
| S5 | Uygulama yerel saati (`DateTime.Now`) kullanır | Tek sunucu, tek saat dilimi varsayımı; ileride UTC |
| S6 | SQL Server LocalDB sadece Windows'ta çalışır | Dağıtımda gerçek SQL Server kullanılır (bkz. dagitim.md) |
