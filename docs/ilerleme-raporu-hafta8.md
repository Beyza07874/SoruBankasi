# Kısa İlerleme Raporu — Ara Sürüm v0.1.0 (8. Hafta)

**Proje:** P02 — Kazanım Bazlı Soru Bankası ve Otomatik Sınav · **Geliştirici:** Beyza Genç

## Tamamlanan modüller

| Hafta | Modül | Kanıt |
|---|---|---|
| 3 | Mimari, ER diyagramı, depo | README, 4 katmanlı çözüm |
| 4 | Veritabanı, ilişkiler, kısıtlar, indeksler, örnek veri, CRUD | `AppDbContext`, Migrations, `DbSeeder`, `KazanimService` |
| 5 | Kayıt/giriş, BCrypt, cookie oturum, roller, hesap kilidi | `HesapService`, `HesapController`, `docs/guvenlik-notu.md` |
| 6 | Kazanım etiketli soru bankası (N-N), tür, zorluk, filtreleme | `SoruService`, `SoruController`, `SoruKazanim` tablosu |
| 7 | Otomatik sınav oluşturucu, dengeli rastgele seçim, tohum | `SoruSecici`, `SinavService`, `SinavController`, `docs/sinav-algoritmasi.md` |
| 8 | Uçtan uca entegrasyon, ara sürüm | Sürüm `0.1.0`, Git etiketi `v0.1.0`, `docs/demo-senaryosu.md` |

## Entegrasyon

```
Giriş (cookie: KullaniciId + Rol)
  └─> [Authorize(Roles="Ogretmen")]
        ├─> Kazanımlar (CRUD)
        ├─> Soru Bankası (OgretmenId ile sahiplik, SORUKAZANIM ile etiket)
        └─> Sınav Oluşturucu (soru bankasından havuz → SoruSecici → SINAVSORU)
```

## Bu sürümdeki önemli değişiklikler

- **Soru–kazanım ilişkisi 1-N'den N-N'ye çevrildi.** Önceden `Soru.KazanimId` ile her soru tek kazanıma bağlıydı;
  6. hafta planı bir sorunun birden çok kazanımı ölçebilmesini istiyor. `SORUKAZANIM` ara tablosu eklendi.
- Kimlik doğrulama tamamlandı: giriş/kayıt sayfaları, cookie oturumu, rol kontrolü, hesap kilidi.
- Metin alanlarına uzunluk sınırları, `Kazanim.Kod`'a benzersiz indeks, `Soru.Tip` ve `Soru.Zorluk`'a filtre indeksleri eklendi.
- `Sinav.Tohum` (rastgele seçimi tekrar üretebilmek için) ve `Cevap.SecenekId` (9. hafta için) alanları eklendi.
- Arayüz Türkçeleştirildi, menü role göre düzenlendi.

## Bilinen eksikler / sonraki adımlar

- 9. hafta: Öğrencinin sınava girmesi ve cevapların kaydı (`SONUC`, `CEVAP` tabloları hazır).
- 10. hafta: Açık uçlu cevaplar için AI ön puan (`Soru.AnahtarNoktalar`, `Cevap.AiOnPuan` hazır).
- 11–12. hafta: Kazanım analizi ve PDF dışa aktarma.
- 13. hafta: `SoruSecici` için birim testleri (algoritma veritabanından bağımsız, test edilebilir).
