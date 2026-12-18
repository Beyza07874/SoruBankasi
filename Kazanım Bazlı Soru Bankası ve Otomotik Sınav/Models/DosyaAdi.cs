namespace Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;

// İndirilen dosyaların (PDF, CSV) adı sınav başlığından üretilir.
// Windows'un kabul etmediği karakterler (\ / : * ? " < > |) temizlenir; Türkçe harfler kalır.
public static class DosyaAdi
{
    public static string Temizle(string baslik, string varsayilan = "Sinav")
    {
        var gecersiz = Path.GetInvalidFileNameChars().Concat(new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' }).ToHashSet();
        var temiz = new string((baslik ?? string.Empty).Where(c => !gecersiz.Contains(c) && !char.IsControl(c)).ToArray())
            .Trim()
            .Replace(' ', '_');
        return temiz.Length == 0 ? varsayilan : temiz;
    }
}
