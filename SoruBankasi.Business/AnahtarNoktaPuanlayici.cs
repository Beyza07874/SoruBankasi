using System.Globalization;
using System.Text.RegularExpressions;

namespace SoruBankasi.Business;

// AÇIK UÇLU CEVAP İÇİN ANAHTAR NOKTA (RUBRİK) YARDIMCISI (10. hafta)
//
// Rubrik = sorunun "AnahtarNoktalar" alanı. Öğretmen noktaları noktalı virgülle (;) veya alt satırla ayırır:
//   "mekanik: hareket ve kuvvet; optik: ışık; termodinamik: ısı ve sıcaklık"
// Her nokta EŞİT ağırlıktadır. 3 noktadan 2'si karşılandıysa öneri = sorunun puanının 2/3'ü.
//
// Bu sınıf ayrıca yapay zekâ çalışmadığında kullanılan YEDEK yöntemi içerir: anahtar kelime eşleştirme.
// Veritabanını tanımaz; bu yüzden birim testi yazması kolaydır (13. hafta).
public static class AnahtarNoktaPuanlayici
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Anlam taşımayan kelimeler eşleştirmede sayılmaz
    private static readonly HashSet<string> DolguKelimeler = new()
    {
        "ve", "ile", "veya", "bir", "bu", "şu", "için", "gibi", "da", "de", "ki", "mi",
        "olan", "olarak", "her", "çok", "daha", "en", "ya", "hem", "ama", "fakat", "nedir"
    };

    // "a; b\nc" → ["a", "b", "c"]
    public static List<string> Ayir(string? anahtarNoktalar)
    {
        return (anahtarNoktalar ?? string.Empty)
            .Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length > 0)
            .ToList();
    }

    // Metni küçük harfli kelimelere böler. Türkçe kültür: "I" → "ı", "İ" → "i" doğru dönüşür.
    public static List<string> Kelimeler(string? metin)
    {
        return Regex.Split((metin ?? string.Empty).ToLower(Tr), @"[^\p{L}\p{Nd}]+")
            .Where(k => k.Length >= 3 && !DolguKelimeler.Contains(k))
            .Distinct()
            .ToList();
    }

    // Türkçe ekleri tolere etmek için kelimenin başı (kökü) karşılaştırılır:
    // "hareket" → "harek" ("hareketi", "hareketler" ile eşleşir), "ışık" → "ışı" ("ışığı" ile eşleşir)
    private static string Kok(string kelime) =>
        kelime.Length <= 3 ? kelime : kelime.Substring(0, Math.Min(5, kelime.Length - 1));

    // Bir noktanın anahtar kelimelerinin EN AZ YARISI cevapta geçiyorsa nokta karşılanmış sayılır.
    public static bool NoktaKarsilandiMi(string nokta, List<string> cevapKelimeleri)
    {
        var anahtarlar = Kelimeler(nokta);
        if (anahtarlar.Count == 0) return false;

        int bulunan = anahtarlar.Count(a => cevapKelimeleri.Any(c => c.StartsWith(Kok(a))));
        return bulunan * 2 >= anahtarlar.Count;
    }

    // Karşılanan noktaların SIRA numaraları (1'den başlar)
    public static List<int> KarsilananNoktalar(string? cevap, List<string> noktalar)
    {
        var cevapKelimeleri = Kelimeler(cevap);
        var sonuc = new List<int>();
        for (int i = 0; i < noktalar.Count; i++)
        {
            if (NoktaKarsilandiMi(noktalar[i], cevapKelimeleri))
                sonuc.Add(i + 1);
        }
        return sonuc;
    }

    // Puanı KOD hesaplar (yapay zekâya hesap yaptırılmaz): karşılanan / toplam × sorunun puanı
    public static decimal PuanHesapla(int karsilanan, int toplamNokta, decimal maksimumPuan)
    {
        if (toplamNokta <= 0 || maksimumPuan <= 0) return 0;
        karsilanan = Math.Clamp(karsilanan, 0, toplamNokta);
        return Math.Round(maksimumPuan * karsilanan / toplamNokta, 0, MidpointRounding.AwayFromZero);
    }

    // "1,3" ↔ [1, 3]
    public static string SiraMetni(IEnumerable<int> siralar) => string.Join(",", siralar.OrderBy(x => x));

    public static HashSet<int> SiralariOku(string? metin) =>
        (metin ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out int n) ? n : -1)
            .Where(n => n > 0)
            .ToHashSet();
}
