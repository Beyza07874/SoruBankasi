# Final Sunum Taslağı (15. Hafta)

> Bu bir **taslaktır**. Slaytları kendi cümlelerinle hazırla; ders planına göre sunumu ve demoyu öğrencinin kendisinin
> hazırlaması bekleniyor. Önerilen süre: 10 dk sunum + demo, 5 dk soru.

| # | Slayt | İçerik | Süre |
|---|---|---|---|
| 1 | Başlık | Kazanım Bazlı Soru Bankası ve Otomatik Sınav · adın · ders · v1.0.0 | 15 sn |
| 2 | Problem | Öğretmenler kazanım dengeli sınav hazırlamakta ve açık uçlu cevapları değerlendirmekte zorlanıyor; zaman kaybı | 45 sn |
| 3 | Çözüm | Tek cümle + döngü şeması: soru bankası → otomatik sınav → uygulama → AI ön değerlendirme → öğretmen onayı → kazanım raporu → zorluk güncelleme | 1 dk |
| 4 | Mimari | README'deki katman şeması; her katmanın görevi; neden katmanlı | 1 dk |
| 5 | Veri modeli | ER diyagramı; N-N örnekleri (soru–kazanım, sınav–soru); benzersiz indeksler | 45 sn |
| 6 | Otomatik sınav algoritması | Round-robin + zorluk kotası + tohum; "aynı tohum = aynı sınav" | 45 sn |
| 7 | Yapay zekâ — nerede, neden, nasıl kontrol altında | README'deki 3 satırlık tablo; "AI önerir, öğretmen karar verir"; yedek yöntemler; günlük | 1,5 dk |
| 8 | Madde ve kazanım analizi | p ve r formülleri; kazanım başarısı = toplam/toplam; neden çubuk grafik | 1 dk |
| 9 | **Canlı demo** | docs/demo-senaryosu.md → v1.0.0 bölümü | 4–5 dk |
| 10 | Kalite | 93 test (birim + entegrasyon), test piramidi, bir hata ayıklama hikâyesi (H2) | 45 sn |
| 11 | Güvenlik | BCrypt, rol + sahiplik, anti-forgery, overposting düzeltmesi, gizli anahtar yönetimi, KVKK (sentetik veri, AI'ya ad gönderilmiyor) | 45 sn |
| 12 | Değerlendirme | Mimari kararların artı/eksileri; bilinen sınırlamalar; ölçeklendirme; yeniden yapsam neyi farklı yapardım | 1 dk |
| 13 | Teşekkür / sorular | Depo adresi, sürüm etiketi | — |

## Olası jüri soruları için hazırlık

`docs/sozlu-hazirlik.md` → **15. Hafta** bölümü ve diğer haftalar. Özellikle hazırlan:

- "AI puanı yanlışsa ne olur?" → nota yansımaz, öğretmen onayı şart; tutarlılık uyarısı; günlük.
- "Bu formülü elle hesaplar mısın?" → bir kazanımın yüzdesini ve bir sorunun p değerini kâğıtta hesaplayabil.
- "Bu kodu satır satır açıkla." → `SoruSecici.Sec`, `MaddeAnalizi.Hesapla`, `KazanimHesaplayici.Hesapla`, `DegerlendirmeService.TopluOnaylaAsync`.
- "Testlerin ne kadarını kapsıyor?" → %100 hedeflenmedi, neden; hangi riskli akışlar test edildi.
- "Neden SQLite ile test ettin ama SQL Server kullanıyorsun?" → testler hızlı ve bağımsız olsun diye bellek içi gerçek SQL veritabanı; EF Core ikisinde aynı sorguları üretir. Fark: SQLite bazı ondalık işlemleri desteklemez, bu yüzden hesaplar bellekte yapılıyor.
- "Proje dosyaların neden docs klasörüne düşmüştü?" → dürüstçe anlat: zip yanlış klasöre açılmıştı; Git'le her hafta commit atmanın önemi.
