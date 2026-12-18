# Zorluk Tahmini, Toplu Değerlendirme ve Kazanım Analizi (11–12. Hafta)

## 11. Hafta — Soru zorluk tahmini

### Zorluk nereden geliyor?

Öğretmenin soruya verdiği zorluk (`Soru.Zorluk`) bir **tahmindir**. Sınavlar uygulandıkça gerçek zorluğu öğrencilerin
cevapları gösterir. Sistem üç yöntemi güvenilirlik sırasıyla kullanır:

| Öncelik | Yöntem | Ne zaman | Sınıf |
|---|---|---|---|
| 1 | **Geçmiş veri** – güçlük indeksi (p) | Soru en az **5** kez kesin puanla cevaplanmışsa | `MaddeAnalizi.Hesapla` |
| 2 | **Yapay zekâ** | Veri yetersiz ve API anahtarı varsa | `ZorlukTahminService.LlmIleTahminAsync` |
| 3 | **Kural** | Veri de API de yoksa | `MaddeAnalizi.KuralIleTahmin` |

### Madde analizi (klasik test kuramı)

**Güçlük indeksi (p)** = öğrencilerin o sorudaki ortalama başarı oranı.

```
p = (her öğrencinin bu sorudan aldığı puan / sorunun puanı) değerlerinin ortalaması
```

Çoktan seçmelide bu "doğru yapanların oranı"dır. Açık uçluda kısmi puanlar da hesaba girer.

| p | Zorluk |
|---|---|
| p ≥ 0,70 | Kolay |
| 0,40 ≤ p < 0,70 | Orta |
| p < 0,40 | Zor |

**Ayırt edicilik indeksi (r)**: Soru, sınavı iyi geçen öğrenciyi zayıf olandan ayırabiliyor mu?

```
Öğrenciler sınav toplam puanına göre sıralanır.
Üst grup = en başarılı %27, alt grup = en başarısız %27
r = üst grubun bu sorudaki ortalama başarısı − alt grubun bu sorudaki ortalama başarısı
```

| r | Yorum |
|---|---|
| ≥ 0,30 | İyi |
| 0,20 – 0,30 | Düzeltilebilir |
| 0 – 0,20 | Zayıf |
| < 0 | **Negatif**: zayıf öğrenciler daha çok yapmış → cevap anahtarı / soru hatalı olabilir (sistem uyarır) |

r için her grupta en az 2 kişi gerekir (en az 8 öğrenci). %27, klasik test kuramında üst/alt grup için kullanılan değerdir.

**Neden sadece "Tamamlandı" sonuçlar?** Onay bekleyen bir sonucun toplam puanı henüz eksiktir; öğrenciyi yanlış gruba
koyar ve r'yi bozar. Bu yüzden madde analizine sadece bütün puanları kesinleşmiş sonuçlar girer.

### Tahminin bankaya yansıması

- Tahmin `Soru.TahminiZorluk` alanına yazılır; **asıl zorluk (`Soru.Zorluk`) değişmez**.
- **Zorluk Analizi** sayfasında tahmin farklıysa satır sarı görünür; öğretmen **Uygula** derse `Zorluk` güncellenir.
  Bundan sonraki otomatik sınavlar yeni zorlukla dengelenir.
- **Veriye dayalı tahminleri bankaya uygula** düğmesi sadece **geçmiş veriden** gelen tahminleri toplu uygular.
  AI ve kural tahminleri veriye dayanmadığı için tek tek incelenmelidir.
- Soru düzenlenince eski tahmin silinir (artık o soruya ait değildir).

### AI tahmini yanılırsa?

- Veri biriktikçe AI tahmini kendiliğinden **geçmiş veriye** bırakır.
- AI'nın verdiği tahmin ayrıca `AiZorlukTahmini` alanında saklanır. Sonradan yeterli veri gelince ikisi karşılaştırılır
  ve sayfada **"AI tahmini isabeti: %X (tutan / karşılaştırılan soru)"** gösterilir (**tahmin doğrulama**).
- AI yanıtı 1-3 dışında veya bozuksa reddedilir, kural tahmini kullanılır.
- Bir analizde en fazla 10 soru AI'ya sorulur (süre ve API kotası).

## 11. Hafta — Yarı otomatik (toplu) değerlendirme

**Değerlendirme → Toplu değerlendirme** sayfası:

1. Onay bekleyen açık uçlu cevaplar **(sınav, soru)** çiftine göre gruplanır: aynı soruya verilen bütün cevaplar alt alta.
2. Her satırda cevap, karşılanan anahtar noktalar, AI önerisi ve **AI önerisiyle dolu** bir puan kutusu var.
3. Öğretmen gerekirse puanı değiştirir, onaylayacaklarını işaretler (grup için "hepsini seç"), **Seçilenleri onayla**.
4. Uyarılı (tutarsızlık) cevaplar ve önerisi olmayanlar **varsayılan olarak işaretsiz** gelir.

**Neyi hızlandırıyor?** Her cevap için ayrı sayfa açıp kapatmak yerine bir sınıfın bütün cevapları tek ekranda, tek
tıkla onaylanır. Aynı soruya verilen cevapları yan yana görmek puanlamayı da **tutarlı** yapar.

**Güvence:** Onay yine öğretmenin; işaretlenmeyen cevap kesinleşmez. Puan 0 – soru puanı aralığında olmalı,
yoksa o satır atlanır ve hata listelenir. Toplu onaylanan cevaplar `TopluOnay = true` ile işaretlenir (şeffaflık).
Bütün değişiklikler tek `SaveChanges` ile (tek işlemde) kaydedilir.

## 12. Hafta — Sonuç ve kazanım analizi

### Kazanım başarısı nasıl hesaplanıyor? → `KazanimHesaplayici.Hesapla`

```
Kazanım başarısı (%) = o kazanımı ölçen sorulardan ALINAN puanların toplamı
                       / ALINABİLECEK puanların toplamı × 100
```

Örnek: M.9.1.1'i ölçen 10 ve 15 puanlık iki soru var, 2 öğrenci girdi → alınabilecek (10 + 15) × 2 = 50.
Öğrenciler toplam 30 aldıysa başarı %60.

| Karar | Neden |
|---|---|
| Ortalamaların ortalaması değil, **toplam / toplam** | 15 puanlık soru 10 puanlıktan daha çok ağırlık taşır |
| İki kazanımlı soru **iki kazanıma da** tam sayılır | Soru iki kazanımı da ölçüyor (N-N) |
| Onay bekleyen cevap **hesaba girmez**, "eksik veri" olarak raporlanır | 0 sayılsa başarı olduğundan düşük çıkardı (ör. %100 yerine %33) |
| Puanı 0 olan (tanımsız) soru hesaba girmez | Sıfıra bölme hatası |

Düzeyler: **≥ %70 kazanıldı**, **%50–70 kısmen**, **< %50 kazanılamadı**.

### Raporlar

| Rapor | Adres | İçerik |
|---|---|---|
| Genel | `/Rapor` | Bütün sınavlardaki kazanım başarısı + sınav listesi (teslim eden, kesinleşen, ortalama) |
| Sınav (sınıf) | `/Rapor/Sinav/{id}` | Grafik, kazanım tablosu, öğrenci × kazanım tablosu, öneri metni, CSV/PDF |
| Öğrenci | `/Rapor/Ogrenci/{sonucId}` | Öğrencinin kazanımları, sınıf ortalamasıyla karşılaştırma, tekrar önerisi |

### Grafik türü neden yatay çubuk?

Kazanımlar **kategoridir** ve birbirleriyle karşılaştırılır; yatay çubukta uzun kazanım kodları solda rahat okunur.
**Pasta grafik kullanılmadı:** kazanım yüzdelerinin toplamı 100 etmez, parçalar bir bütünün dilimleri değildir.
%50 ve %70 eşikleri ince çizgiyle, öğrenci raporunda sınıf ortalaması siyah çizgiyle gösterilir.
Değer sadece renkle değil yazıyla da verilir (renk körlüğü / erişilebilirlik).
Grafik harici kütüphane olmadan HTML + CSS ile çizilir (internet gerekmez, yazdırılabilir).

**Yanıltıcı grafikten kaçınma:** Eksen her zaman %0'dan başlar ve %100'de biter (kesik eksen yok).

### Dışa aktarma

- **CSV (Excel):** UTF-8 **BOM** ile yazılır (Excel Türkçe harfleri doğru açar), ayırıcı `;` (Türkçe Excel).
  `=`, `+`, `-`, `@` ile başlayan hücrelerin başına `'` eklenir (**CSV/formül enjeksiyonu** önlemi).
- **PDF:** QuestPDF; özet, kazanım tablosu (çubuklu), öğrenci tablosu (sayfaya sığması için en fazla 8 kazanım sütunu).

### AI rapor özeti

"Yapay zekâ ile özet üret" düğmesi (her sayfa açılışında değil, istenince) LLM'e **sadece** kazanım kodu, açıklaması,
soru sayısı ve yüzdesini gönderir; **öğrenci adı gönderilmez**. API yoksa kural tabanlı özet gösterilir:
en başarılı/en zayıf kazanım, %50 altındakiler için "yeniden işlenmeli", tek soruyla ölçülen kazanımlar için uyarı,
eksik veri notu.

### Rapor hangi kararlara yardımcı olur?

- Hangi kazanım **yeniden anlatılmalı**, hangisi geçilebilir.
- Hangi öğrenciye **hangi konuda** destek gerekir (öğrenci × kazanım tablosu).
- Soru bankasında hangi kazanımın **az soruyla** ölçüldüğü (güvenilirlik).
