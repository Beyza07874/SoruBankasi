# PDF Dışa Aktarma ve AI Ön Değerlendirme (9–10. Hafta)

## Modüller ve dosyalar

| İş | Business (iş kuralı) | Web (Controller / View) |
|---|---|---|
| PDF dışa aktarma | `SinavPdfService` (QuestPDF) | `SinavController.Pdf`, `Views/Sinav/Detay` ve `Index` butonları |
| Sınava girme, teslim, sonuç | `SinavUygulamaService` | `SinavUygulamaController`, `Views/SinavUygulama/*` |
| Öğretmen: sınav sonuçları | `SinavUygulamaService.SinavSonuclariAsync` | `SinavController.Sonuclar`, `Views/Sinav/Sonuclar` |
| AI ön değerlendirme | `AcikUcluDegerlendirmeService`, `AnahtarNoktaPuanlayici`, `YapayZekaAyarlari` | – (teslimde otomatik çalışır) |
| Öğretmen onayı, AI günlüğü | `DegerlendirmeService` | `DegerlendirmeController`, `Views/Degerlendirme/*` |

## Sınav uygulama akışı

```mermaid
sequenceDiagram
  actor O as Öğrenci
  participant C as SinavUygulamaController
  participant S as SinavUygulamaService
  participant D as DegerlendirmeService
  participant AI as AcikUcluDegerlendirmeService
  O->>C: Sınava başla (POST Baslat)
  C->>S: BaslatAsync → SONUC (BaslangicTarihi)
  O->>C: Teslim (secim[soruId], acik[soruId])
  C->>S: TeslimEtAsync → her soru için CEVAP (tek SaveChanges)
  C->>D: SonucIcinOnDegerlendirmeAsync
  D->>AI: her dolu açık uçlu cevap için DegerlendirAsync
  AI-->>D: AiOnPuan, geri bildirim, uyarı (Puan hâlâ null)
  C-->>O: Sonuç sayfası (açık uçlu: "Değerlendiriliyor")
```

## Puan ve durum kuralları

| Cevap | `Puan` (kesin) | Ne zaman |
|---|---|---|
| Çoktan seçmeli, doğru | sorunun puanı | Teslimde |
| Çoktan seçmeli, yanlış / boş | 0 | Teslimde |
| Açık uçlu, boş | 0 | Teslimde |
| Açık uçlu, dolu | `null` → öğretmenin verdiği puan | **Öğretmen onayında** |

`Sonuc.Durum`: teslim yoksa **DevamEdiyor**, `Puan = null` olan cevap varsa **OnayBekliyor**, yoksa **Tamamlandi**.
`Sonuc.ToplamPuan` = kesinleşen puanların toplamı (`SinavUygulamaService.SonucuGuncelle`).

## AI ön değerlendirme

1. **Rubrik:** Sorunun *anahtar noktaları* (`;` ile ayrılır, her biri eşit puanlı).
2. **Anahtar kelime yöntemi** her zaman çalışır (`AnahtarNoktaPuanlayici`): bir noktanın anlamlı kelimelerinin en az
   yarısı cevapta geçiyorsa (Türkçe ekler için kelime kökü karşılaştırılır) nokta karşılanmış sayılır.
3. **LLM** (API anahtarı varsa): istemde soru + numaralı noktalar + `<<< >>>` arasında cevap. Model sadece
   `{"maddeler":[{"no":1,"karsilandi":true,"gerekce":"…"}],"geri_bildirim":"…"}` döndürür. `temperature = 0`.
4. **Puanı kod hesaplar:** karşılanan / toplam × sorunun puanı.
5. **Hatalı çıktı yönetimi:** HTTP hata kodu, 30 sn zaman aşımı, JSON olmayan yanıt, eksik alan → anahtar kelime sonucuna
   düşülür ve öğretmene uyarı yazılır. Olmayan madde numaraları yok sayılır.
6. **Tutarlılık:** LLM ile anahtar kelime puanı arasındaki fark sorunun puanının %40'ından fazlaysa uyarı.
7. **Günlük:** Her LLM çağrısı `AiKullanimKayitlari` tablosuna (istem, yanıt, süre, başarı) yazılır.

## Ayarlar

`appsettings.json`:

```json
"YapayZeka": {
  "ApiAnahtari": "",
  "BaseUrl": "https://generativelanguage.googleapis.com/v1beta/openai/",
  "Model": "gemini-2.5-flash",
  "ZamanAsimiSaniye": 30
}
```

API anahtarı **User Secrets**'a yazılır (`YapayZeka:ApiAnahtari`), depoya konmaz. OpenAI kullanmak için
`BaseUrl = https://api.openai.com/v1/`, `Model = gpt-4o-mini`.

## Bilinen sınırlar / sonraki adımlar

- Öğrenci, tarihi gelmemiş sınava da girebiliyor (demo kolaylığı). İstenirse `BaslatAsync`'te `Tarih` kontrolü eklenir.
- Taslak cevaplar sadece öğrencinin tarayıcısında (localStorage) tutulur; başka bilgisayardan devam edilirse boş gelir.
- AI değerlendirmesi teslim isteği sırasında yapılır; çok sayıda açık uçlu soruda teslim birkaç saniye sürebilir.
