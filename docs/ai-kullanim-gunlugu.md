# Yapay Zekâ Kullanım Günlüğü

Bu günlükte projede yapay zekânın **nerede, ne için** kullanıldığı ve sonucun nasıl **kontrol edildiği** yazılır.
AI'dan gelen her kodu okuyup açıklayabilmek öğrencinin sorumluluğundadır.

> ⚠️ 3–4. haftaların kayıtlarını ve "kendin doldur" yazan yerleri kendi deneyimine göre doldur.

| Hafta | Araç | Ne için kullanıldı? | Benim yaptığım / kontrol | Sonuç |
|---|---|---|---|---|
| 3 | | | | |
| 4 | | | | |
| 5–8 | Claude | Giriş/kayıt ve oturum yapısı; soru–kazanım ilişkisinin N-N'ye çevrilmesi; soru bankası ve filtreleme; sınav seçim algoritması (`SoruSecici`); örnek sorular; dokümanlar | *(Kendin doldur: hangi kodu okuyup anladın, neyi test ettin, neyi değiştirdin?)* | *(Test sonucuna göre doldur)* |
| 9 | Claude | QuestPDF ile PDF şablonu (`SinavPdfService`); sınav uygulama akışı (`SinavUygulamaService`, `SinavUygulamaController`, Coz/Sonuc sayfaları); süre sayacı ve taslak (JS) | *(Kendin doldur: PDF'te Türkçe karakter testini yaptın mı? Teslimden sonra Cevaplar tablosunu kontrol ettin mi?)* | *(Test sonucuna göre doldur)* |
| 10 | Claude | Rubrik → istem tasarımı, LLM çağrısı ve JSON doğrulama (`AcikUcluDegerlendirmeService`); anahtar kelime yedeği (`AnahtarNoktaPuanlayici`); öğretmen onay akışı (`DegerlendirmeService`, Degerlendirme sayfaları) | *(Kendin doldur: istemde neyi değiştirdin? Aynı cevabı iki kez değerlendirip sonucu karşılaştırdın mı?)* | *(Test sonucuna göre doldur)* |
| 9–10 (düzeltme) | Claude | 9–10. hafta kodunun yanlışlıkla `docs` klasörüne kopyalandığının tespiti, projenin tek klasörde birleştirilmesi | *(Kendin doldur: TEMIZLE.bat'ı çalıştırdın mı, Add-Migration oluştu mu?)* | |
| 11 | Claude | Madde analizi (güçlük p, ayırt edicilik r) formülleri ve `MaddeAnalizi` sınıfı; zorluk tahmini istemi ve JSON doğrulama (`ZorlukTahminService`); LLM çağrısının ortak `LlmIstemcisi` sınıfına ayrılması; toplu değerlendirme ekranı | *(Kendin doldur: p ve r'yi bir soru için elle hesaplayıp ekrandakiyle karşılaştır)* | |
| 12 | Claude | Kazanım başarısı formülü (`KazanimHesaplayici`), rapor sayfaları, CSS çubuk grafik, CSV (BOM, `;`, formül enjeksiyonu) ve PDF rapor; rapor özeti istemi | *(Kendin doldur: bir kazanımın yüzdesini Excel'de elle hesaplayıp raporla karşılaştır)* | |
| 13 | Claude | Test senaryoları ve sınır durumu önerileri; xUnit + SQLite entegrasyon testleri; kod incelemesiyle bulunan hatalar (süre/alert, overposting, günlük gizliliği) | *(Kendin doldur: Test Gezgini sonucu; bir testi bilerek bozup kırmızıya döndüğünü gör)* | |
| 14–15 | Claude | README, kurulum, teknik doküman, dağıtım, sözlü hazırlık ve sunum taslakları; arayüz iyileştirmeleri | *(Kendin doldur: dokümanlardaki her adımı kendin denedin mi? Sunumu kendi cümlelerinle hazırla)* | |

## Öğrendiklerim (kendi cümlelerinle)

- 
- 

## Uygulamanın kendi yapay zekâ kullanımı (10–12. hafta)

Uygulama LLM API'sini üç yerde çağırır: açık uçlu cevap ön değerlendirmesi (10), soru zorluk tahmini (11) ve
kazanım raporu özeti (12). Bütün çağrılar `LlmIstemcisi` sınıfından geçer. Her çağrı (istem, yanıt, süre, başarı/hata)
veritabanındaki **AiKullanimKayitlari** tablosuna yazılır ve öğretmen menüsünde **Değerlendirme → AI kullanım günlüğü**
sayfasında görüntülenir; her öğretmen sadece kendi işlemlerinin kayıtlarını görür. Öğrencinin adı API'ye gönderilmez.
