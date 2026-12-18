# Test Raporu (13. Hafta)

## 1. Test yaklaşımı (test piramidi)

```
        ▲  Elle uçtan uca test  → demo senaryosu (docs/demo-senaryosu.md), her sürümden önce
       ▲▲▲ Entegrasyon testleri → 25 test: servis + gerçek SQL veritabanı (bellek içi SQLite)
    ▲▲▲▲▲▲▲ Birim testleri      → 68 test: saf hesap sınıfları, veritabanı yok, milisaniyeler içinde
```

Piramidin tabanı geniştir: **birim testleri** hızlı ve çok sayıdadır; **entegrasyon testleri** daha yavaştır ve
kritik akışları (sınav → teslim → AI → onay → rapor) uçtan uca dener; elle yapılan uçtan uca test en üstte, en azdır.

| | Birim testi | Entegrasyon testi |
|---|---|---|
| Neyi test eder? | Tek bir sınıf / metot | Birden çok parçanın birlikte çalışması (servis + EF Core + veritabanı) |
| Veritabanı | Yok | Bellek içi SQLite (her test kendi boş veritabanıyla başlar) |
| Örnek | `MaddeAnalizi.Hesapla` p'yi doğru hesaplıyor mu? | Öğrenci teslim edince açık uçlu "onay bekliyor" mu, öğretmen onaylayınca sonuç "tamamlandı" mı? |

Bu ayrımı mümkün kılan tasarım: hesap yapan sınıflar (`SoruSecici`, `AnahtarNoktaPuanlayici`, `MaddeAnalizi`,
`KazanimHesaplayici`) veritabanını tanımıyor, sadece verilen listeyle çalışıyor.

## 2. Çalıştırma

- Visual Studio: **Test → Test Gezgini → Tümünü Çalıştır**
- Komut satırı (çözüm klasöründe): `dotnet test`
- Kapsam (coverage) ölçümü: `dotnet test --collect:"XPlat Code Coverage"` → `TestResults/…/coverage.cobertura.xml`

## 3. Test listesi

### Birim testleri (68)

| Sınıf | Test | Ne doğrulanıyor |
|---|---|---|
| `SoruSeciciTestleri` (11) | AyniTohum_AyniSinaviUretir | Tohum (seed) → tekrar üretilebilirlik |
| | SorularTekrarlanmaz_BirdenCokKazanimliSoruDahil | İki kazanımlı soru iki kez seçilmez |
| | ZorlukKotalariAynenUygulanir | 3 kolay / 2 orta / 1 zor isteği tam karşılanır |
| | KazanimDengesi_HerKazanimdanSoruGelir | Round-robin dengesi |
| | SinavKagidiKolaydanZoraSiralanir | Kâğıt sırası |
| | YeterliSoruYoksa_AnlasilirHataDoner · BosHavuz_HataDoner | **Sınır durumları** |
| | PuanlarToplami100Olur (1, 3, 7, 50 soru) | Toplam hep 100, puanlar arası fark ≤ 1 |
| `AnahtarNoktaPuanlayiciTestleri` (13) | Ayir_… · Kelimeler_TurkceBuyukHarfleriDogruKucultur | Rubrik ayırma, Türkçe "I/İ" dönüşümü |
| | TurkceEkler_KokSayesindeEslesir · AlakasizCevap_… | "ışığı" ↔ "ışık" eşleşmesi, alakasız cevap 0 |
| | PuanHesapla_OranliVeYuvarlanmis (6 durum) · PuanHesapla_NoktaYoksa_Sifir | Yuvarlama, sınır, **sıfıra bölme** |
| `MaddeAnaliziTestleri` (14) | GuclukIndeksi_… · AzVeri_… · VeriYoksa_… | p hesabı, en az 5 veri kuralı |
| | SeviyeEsikleri (0,70 / 0,69 / 0,40 / 0,39 / 0 / 1) | **Sınır değerler** |
| | AyirtEdicilik_IyiSoruPozitif · AyirtEdicilik_NegatifSoruTespitEdilir | Üst/alt %27 grubu, hatalı soru tespiti |
| | AralikDisiOranlar_… · Kural_… | Hatalı veri, veri yokken kural tahmini |
| `KazanimHesaplayiciTestleri` (11) | BasariYuzdesi_ToplamBoluToplamdir | %60 örneği elle hesaplanıp karşılaştırıldı |
| | IkiKazanimliSoru_… · OnayBekleyenCevap_… · PuaniTanimsizSoru_… | N-N, **eksik veri**, sıfıra bölme |
| | DuzeyVeRenkEsikleri (4) · KuralOzeti_ZayifKazanimiOnerir | %50 / %70 eşikleri, öneri metni |
| `YapayZekaYanitiTestleri` (12) | AcikUclu_GecerliJson / KodBlogu / UydurmaNumaralar | LLM yanıtı çözümleme |
| | AcikUclu_BozukYanit_IstisnaFirlatir (3) · Zorluk_GecersizYanit_… (4) | **Hatalı AI çıktısı yönetimi** |
| `CsvTestleri` (7) | AlanKacisi (6) · Null_BosMetinOlur | `;` ve tırnak kaçışı, **formül enjeksiyonu** |

### Entegrasyon testleri (25)

| Sınıf | Test | Ne doğrulanıyor |
|---|---|---|
| `SinavAkisiTestleri` (14) | Baslat_IkiKezCagrilinca_AyniKayitDoner | Sayfa yenilenince yeni kayıt açılmaz |
| | Teslim_DogruSik_TamPuan_AcikUcluOnayBekler | Puan hesabı, durum, boş sorular da kaydedilir |
| | Teslim_BaskaSorununSikki_GonderilirseSifirSayilir | Elle değiştirilmiş form |
| | Teslim_HepsiBos_SifirVeTamamlandi · Teslim_IkinciKez_Reddedilir | Sınır durumu, çift teslim |
| | Teslim_BaskaOgrencininKaydi_Reddedilir | Yetkisiz erişim |
| | AiOnerisi_OnaysizNotaYansimaz | **AI puanı nihai sayılmaz** |
| | OgretmenOnayi_PuaniKesinlestirir_… · AralikDisiPuan (2) · BaskaOgretmen | Onay akışı, doğrulama, sahiplik |
| | TopluOnay_… (3) | Toplu onay, atlanan satırlar, sahiplik |
| `AnalizEntegrasyonTestleri` (8) | ZorlukAnalizi_… (2) · VeriyeDayaliTahmin_BankayaUygulanir · ZorlukUygula_BaskaOgretmen… | Madde analizi gerçek veriyle, bankaya yansıma |
| | SinavRaporu_… (2) · Raporlar_SahiplikKontrolu · CsvDisaAktarma_… | Kazanım raporu, eksik veri, sahiplik, BOM |
| `PdfTestleri` (3) | SinavPdf_… · RaporPdf_Uretilir | Türkçe karakterli PDF'ler hatasız üretiliyor |

## 4. Sonuçlar

| Tarih | Ortam | Birim | Entegrasyon | Not |
|---|---|---|---|---|
| 09.12.2026 | Geliştirme sırasında (Linux, .NET 9 derleyicisi) | **68 / 68 geçti** | — | Entegrasyon testleri EF Core + SQLite paketleri gerektirdiği için bu ortamda çalıştırılamadı; kod derlendi |
| 18.12.2026 | Windows, .NET 10, `dotnet test` | **68 / 68 geçti** | **25 / 25 geçti** | Satır kapsamı: genel %22.7, Business katmanı %54.8 (coverlet) |

> Testleri yeniden çalıştırmak için: Visual Studio → Test Gezgini → Tümünü Çalıştır, ya da çözüm klasöründe `dotnet test`.

## 5. Neden %100 kapsam hedeflenmedi?

- Kapsam "hangi satır çalıştı"yı ölçer, "doğru mu çalıştı"yı değil. %100 kapsam hatasız kod demek değildir.
- Razor görünümleri, `Program.cs`, basit controller yönlendirmeleri gibi kodu test etmenin maliyeti yüksek, faydası düşüktür.
- Öncelik **iş kuralları ve riskli akışlardır**: puanlama, seçim algoritması, sahiplik, AI çıktısının doğrulanması.
  Bu kısımların kapsamı yüksek tutuldu. Hedef: Business katmanında ~%70+.

## 6. Sadece "mutlu yol" test edilmedi

Her modülde hatalı / sınır girdiler de test edildi: boş havuz, yetersiz soru, sıfıra bölme, aralık dışı puan, başka
öğretmenin / öğrencinin verisi, bozuk AI yanıtı, çift teslim, elle değiştirilmiş form, onay bekleyen (eksik) veri.

## 7. Düzeltilen hatalar

Bkz. [hata-listesi.md](hata-listesi.md).
