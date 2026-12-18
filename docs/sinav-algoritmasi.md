# Otomatik Sınav: Seçim Algoritması (7. Hafta)

Kod: `SoruBankasi.Business/SoruSecici.cs` · Çağıran: `SinavService.OlusturAsync`

## Girdi
- Öğretmenin seçtiği **kazanımlar**
- **Zorluk dağılımı:** kaç kolay, kaç orta, kaç zor
- **Soru türü:** hepsi / sadece çoktan seçmeli / sadece açık uçlu
- **Tohum (seed):** boşsa rastgele üretilir ve sınavla birlikte kaydedilir

## Adımlar

```mermaid
flowchart TD
    A[Havuz: öğretmenin, seçili kazanımlardan en az birini ölçen soruları] --> B{Her zorlukta yeterli soru var mı?}
    B -- Hayır --> H[Hata: hangi zorlukta kaç eksik]
    B -- Evet --> C[Tohumla karıştır: kazanım sırası + her kazanımın soru listesi]
    C --> D[Round-robin: kazanımları sırayla dolaş]
    D --> E[Her kazanımdan: seçilmemiş + kotası dolmamış, kotası en çok kalan zorluktaki soru]
    E --> F{İstenen sayıya ulaşıldı mı?}
    F -- Hayır --> D
    F -- Evet --> G[Kolaydan zora sırala, puanları dağıt, kaydet]
```

1. **Ön kontrol:** Her zorlukta havuzdaki soru sayısı istenenden az ise anlamlı bir hata verilir
   (ör. "yeterli zor soru yok: istenen 3, bankada 1").
2. **Karıştırma (Fisher–Yates):** Kazanım sırası ve her kazanımın aday soruları `new Random(tohum)` ile karıştırılır.
   Karıştırmadan önce Id'ye göre sıralanır, böylece **aynı tohum + aynı havuz = aynı sınav** olur.
3. **Round-robin (kazanım dengesi):** Her turda her kazanımdan en fazla 1 soru alınır. Bir kazanımın sorusu bitince
   sıradakine geçilir; böylece bir kazanım sınavı "yutamaz".
4. **Zorluk dengesi:** Her zorluğun kalan kotası tutulur. Kotası biten zorlukta soru alınmaz; seçenek varsa kotası
   en çok kalan zorluk önce seçilir (zorluklar kazanımlara yayılır).
5. **Tekrar önleme:** Seçilen soru Id'leri bir `HashSet`'te tutulur. İki kazanıma bağlı soru iki listede de görünür
   ama sadece bir kez seçilir. Veritabanında da `SINAVSORU (SinavId, SoruId)` birleşik anahtarı aynı sorunun bir sınava
   iki kez girmesini engeller.
6. **Sıralama ve puan:** Sorular kolaydan zora dizilir. Puan eşit dağıtılır, toplam her zaman 100:
   `taban = 100 / n`, `kalan = 100 % n` → ilk `kalan` soru `taban + 1` puan alır.
   Örnek 8 soru: 100 / 8 = 12, kalan 4 → 4 soru 13, 4 soru 12 puan.

## Neden her zaman sonuç bulur?
Ön kontrol her zorlukta yeterli soru olduğunu garanti eder. Bir zorlukta kota kaldığı sürece o zorlukta seçilmemiş
en az bir soru vardır ve o soru seçili bir kazanıma bağlıdır; round-robin o kazanıma geldiğinde onu alabilir.
Bu yüzden döngü her turda ilerler.

## Kenar durumlar

| Durum | Davranış |
|---|---|
| Hiç kazanım seçilmedi | "En az bir kazanım seçin." |
| Toplam soru 0 veya 50'den fazla | Hata mesajı |
| Bir zorlukta yeterli soru yok | Hangi zorlukta kaç eksik olduğu söylenir |
| Sorusu olmayan kazanım | Formda seçilemez (kutu pasif) |
| Sınavda kullanılan soru | Bankadan silinemez / düzenlenemez (sınav bozulmasın) |
| Sonucu olan sınav | Silinemez (9. haftadan itibaren) |
