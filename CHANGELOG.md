# Sürüm Geçmişi

Biçim: [Semantic Versioning](https://semver.org/lang/tr/) — `BÜYÜK.KÜÇÜK.YAMA`.
`0.x` = henüz kararlı değil (geliştirme), `1.0.0` = ilk kararlı (final) sürüm.

## [1.0.0] — 15. hafta (final)

### Eklenenler
- **Test projesi** `SoruBankasi.Tests`: 68 birim + 25 entegrasyon testi (xUnit, bellek içi SQLite) — 13. hafta
- Test raporu, düzeltilen hata listesi, adım adım hata ayıklama raporu — 13. hafta
- Kurulum yönergesi, teknik dokümantasyon, dağıtım rehberi, sunum taslağı, 3–15. hafta sözlü notları — 14–15. hafta
- Menüde aktif sayfa vurgusu, "İçeriğe geç" bağlantısı, odak çerçevesi, 404/403/400 için hata sayfası — 14. hafta
- Migration eklenmemişse anlaşılır başlangıç hatası — 14. hafta
- Demo için sentetik sınav sonuçları (`OrnekSonuclariEkle`, sadece geliştirme ortamında) — 15. hafta

### Düzeltilenler
- 9–10. hafta kodunun `docs` klasörüne düşmesi; proje tek klasörde birleştirildi (H1)
- Süre dolunca `alert()` yüzünden geç teslim (H2)
- Kazanım formunda overposting açığı (H3)
- AI kullanım günlüğünün başka öğretmenlere görünmesi (H4)
- Dosya adı temizliğinin işletim sistemine bağlı olması (H5)
- Ayrıntı: `docs/hata-listesi.md`

## [0.3.0] — 11–12. hafta

### Eklenenler
- **Soru zorluk tahmini:** madde analizi (güçlük p, ayırt edicilik r), AI tahmini, kural yedeği, bankaya uygulama,
  AI tahmini isabet ölçümü (`ZorlukTahminService`, `MaddeAnalizi`, Zorluk sayfası)
- **Yarı otomatik (toplu) değerlendirme** ekranı (`Degerlendirme/Toplu`)
- **Kazanım analizi:** genel / sınav / öğrenci raporları, yatay çubuk grafik, öğrenci × kazanım tablosu,
  CSV ve PDF dışa aktarma, AI rapor özeti (`KazanimAnaliziService`, `KazanimHesaplayici`, `RaporPdfService`, Rapor sayfaları)
- Bütün LLM çağrılarının tek sınıftan geçmesi (`LlmIstemcisi`); günlüğe `OgretmenId` ve `SoruId`

## [0.2.0] — 9–10. hafta
- Sınav uygulama (başlat, süre sayacı, taslak, teslim, sonuç), sınav PDF'i (QuestPDF, cevap anahtarı)
- Açık uçlu cevaplarda AI ön değerlendirme (rubrik → istem, JSON doğrulama, anahtar kelime yedeği), öğretmen onayı, AI kullanım günlüğü

## [0.1.0] — 8. hafta (vize ara sürümü)
- Kayıt/giriş (BCrypt, cookie oturum, roller, hesap kilidi), kazanım yönetimi, kazanım etiketli soru bankası,
  otomatik sınav oluşturucu (dengeli rastgele seçim, tohum)
