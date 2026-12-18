using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Madde analizine giren tek bir veri: bir öğrencinin bu sorudaki başarısı ve sınavın tamamındaki başarısı
//   SoruBasariOrani  = aldığı puan / sorunun puanı           (0 – 1)
//   SinavBasariOrani = sınavdan aldığı toplam / sınavın toplamı (0 – 1)
public record MaddeVerisi(decimal SoruBasariOrani, decimal SinavBasariOrani);

// Madde analizinin sonucu
//   Gucluk         = p (güçlük indeksi). Yüksek p = kolay soru.
//   AyirtEdicilik  = r. Soru, iyi öğrenciyi zayıf öğrenciden ayırabiliyor mu?
//   Seviye         = p'den çıkan zorluk (1 kolay, 2 orta, 3 zor). Veri azsa null.
public record MaddeSonucu(int VeriSayisi, decimal? Gucluk, decimal? AyirtEdicilik, int? Seviye);

// MADDE ANALİZİ (11. hafta) — klasik test kuramı
//
// GÜÇLÜK İNDEKSİ (p): Öğrencilerin o sorudaki ortalama başarı oranı.
//   Çoktan seçmelide: doğru yapanların oranı. Açık uçluda: aldıkları puan / sorunun puanı ortalaması.
//   p ≥ 0,70 → kolay · 0,40 ≤ p < 0,70 → orta · p < 0,40 → zor
//
// AYIRT EDİCİLİK İNDEKSİ (r): Sınavın tamamında en başarılı %27'lik grubun bu sorudaki başarısı
//   EKSİ en başarısız %27'lik grubun bu sorudaki başarısı.
//   r ≥ 0,30 iyi · 0,20 – 0,30 düzeltilebilir · r < 0,20 zayıf (soru gözden geçirilmeli).
//   r negatifse zayıf öğrenciler soruyu daha çok yapmış demektir → soruda büyük ihtimalle hata var.
//
// Bu sınıf VERİTABANINI TANIMAZ: sadece verilen listeyle hesap yapar. Bu yüzden birim testi kolaydır (13. hafta).
public static class MaddeAnalizi
{
    // Bu sayıdan az cevapla zorluk "tahmin" edilmez: 2-3 öğrenciden çıkan oran yanıltıcı olur.
    public const int EnAzVeri = 5;

    // Ayırt edicilik için her grupta en az 2 kişi olmalı (2 / 0,27 ≈ 8 öğrenci)
    public const int AyirtEdicilikIcinEnAzVeri = 8;

    public const decimal KolayEsigi = 0.70m;
    public const decimal ZorEsigi = 0.40m;
    public const decimal UstAltGrupOrani = 0.27m;

    public static MaddeSonucu Hesapla(IReadOnlyCollection<MaddeVerisi> veriler)
    {
        int n = veriler.Count;
        if (n == 0)
            return new MaddeSonucu(0, null, null, null);

        // Oranlar 0-1 dışına taşmasın (hatalı veri hesabı bozmasın)
        var temiz = veriler
            .Select(v => new MaddeVerisi(Math.Clamp(v.SoruBasariOrani, 0m, 1m), Math.Clamp(v.SinavBasariOrani, 0m, 1m)))
            .ToList();

        decimal p = Yuvarla(temiz.Average(v => v.SoruBasariOrani));

        decimal? r = null;
        if (n >= AyirtEdicilikIcinEnAzVeri)
        {
            int grup = Math.Max(2, (int)Math.Round(n * UstAltGrupOrani, MidpointRounding.AwayFromZero));
            var sirali = temiz.OrderByDescending(v => v.SinavBasariOrani).ToList();
            decimal ust = sirali.Take(grup).Average(v => v.SoruBasariOrani);
            decimal alt = sirali.Skip(n - grup).Average(v => v.SoruBasariOrani);
            r = Yuvarla(ust - alt);
        }

        int? seviye = n >= EnAzVeri ? SeviyeBul(p) : null;
        return new MaddeSonucu(n, p, r, seviye);
    }

    // p → 1 / 2 / 3
    public static int SeviyeBul(decimal gucluk)
    {
        if (gucluk >= KolayEsigi) return 1;
        if (gucluk >= ZorEsigi) return 2;
        return 3;
    }

    public static string AyirtEdicilikYorumu(decimal? r)
    {
        if (r == null) return "Yetersiz veri";
        if (r >= 0.30m) return "İyi";
        if (r >= 0.20m) return "Düzeltilebilir";
        if (r >= 0m) return "Zayıf";
        return "Negatif (soruyu kontrol edin)";
    }

    // VERİ YOKKEN BASİT KURAL (yedek yöntem): sorunun yapısından kaba bir tahmin.
    // Puan biriktirilir: uzun metin, çok şık, çok anahtar nokta → daha zor.
    // Bu sadece bir başlangıç tahminidir; yeterli cevap toplanınca yerini p indeksine bırakır.
    public static (int Seviye, string Gerekce) KuralIleTahmin(string tip, string metin, int sikSayisi, int anahtarNoktaSayisi)
    {
        int puan = 0;
        var nedenler = new List<string>();
        metin ??= string.Empty;

        if (metin.Length > 200) { puan += 2; nedenler.Add("soru metni uzun"); }
        else if (metin.Length > 100) { puan += 1; nedenler.Add("soru metni orta uzunlukta"); }

        if (tip == SoruTipleri.AcikUclu)
        {
            puan += 1;
            nedenler.Add("açık uçlu");
            if (anahtarNoktaSayisi >= 4) { puan += 2; nedenler.Add($"{anahtarNoktaSayisi} anahtar nokta"); }
            else if (anahtarNoktaSayisi == 3) { puan += 1; nedenler.Add("3 anahtar nokta"); }
        }
        else
        {
            if (sikSayisi >= 5) { puan += 1; nedenler.Add("5 şık"); }
            if (sikSayisi <= 2) { puan -= 1; nedenler.Add("sadece 2 şık (doğru/yanlış)"); }
        }

        int seviye = puan <= 0 ? 1 : puan <= 2 ? 2 : 3;
        string gerekce = nedenler.Count == 0
            ? "Kısa ve basit yapılı soru."
            : "Yapısal ipuçları: " + string.Join(", ", nedenler) + ".";
        return (seviye, gerekce);
    }

    private static decimal Yuvarla(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);
}
