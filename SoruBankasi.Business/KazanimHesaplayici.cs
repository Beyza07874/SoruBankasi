using System.Text;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Hesaba giren tek bir cevap. Puan null = öğretmen onayı bekliyor (henüz kesin değil).
public record KazanimCevapVerisi(
    int OgrenciId, string OgrenciAdi, int SoruId, IReadOnlyList<int> KazanimIdler, decimal? Puan, int MaksimumPuan);

// Bir kazanımın başarısı: bu kazanımı ölçen sorulardan alınan puan / alınabilecek puan
public record KazanimBasarisi(
    int KazanimId, string Kod, string Ders, string Aciklama,
    decimal AlinanPuan, int MaksimumPuan, int SoruSayisi, int CevapSayisi)
{
    public decimal? Yuzde => MaksimumPuan == 0 ? null : Math.Round(100m * AlinanPuan / MaksimumPuan, 1);
}

// Öğrenci × kazanım tablosunun bir satırı
public record OgrenciKazanimSatiri(int OgrenciId, string OgrenciAdi, Dictionary<int, decimal?> KazanimYuzdeleri, decimal? GenelYuzde);

public record KazanimRaporu(
    List<KazanimBasarisi> Kazanimlar,
    List<OgrenciKazanimSatiri> Ogrenciler,
    int KullanilanCevap,
    int EksikVeri)   // Onay bekleyen (puanı kesinleşmemiş) cevap sayısı → hesaba katılmadı
{
    public bool BosMu => Kazanimlar.Count == 0;
}

// KAZANIM BAZLI BAŞARI HESABI (12. hafta)
//
// Kazanım başarısı (%) = o kazanımı ölçen sorulardan ALINAN puanların toplamı / ALINABİLECEK puanların toplamı × 100
//   Örnek: M.9.1.1'i ölçen 2 soru var (10 ve 15 puan), 3 öğrenci girdi.
//          Alınabilecek = (10 + 15) × 3 = 75. Öğrenciler toplam 45 aldıysa başarı = 45 / 75 = %60.
//
// Neden "ortalamaların ortalaması" değil de toplam / toplam?
//   15 puanlık soru 10 puanlıktan daha çok ağırlık taşımalı. Toplam / toplam bunu kendiliğinden yapar.
//
// Bir soru birden fazla kazanımı ölçüyorsa (N-N), puanı HER kazanımın hesabına tam olarak girer.
// Onay bekleyen cevaplar (Puan = null) hesaba KATILMAZ ve "eksik veri" olarak sayılıp raporda gösterilir;
// yoksa yarım kalmış değerlendirme, başarıyı olduğundan düşük gösterirdi.
//
// Bu sınıf veritabanını tanımaz → birim testi kolay (13. hafta).
public static class KazanimHesaplayici
{
    public const decimal KazanildiEsigi = 70m;
    public const decimal KismenEsigi = 50m;

    public static KazanimRaporu Hesapla(IEnumerable<KazanimCevapVerisi> veriler, IReadOnlyDictionary<int, Kazanim> kazanimlar)
    {
        var liste = veriler.ToList();
        var kesin = liste.Where(v => v.Puan != null && v.MaksimumPuan > 0).ToList();
        int eksik = liste.Count(v => v.Puan == null);

        // ---- Kazanım bazında (sınıf geneli) ----
        var kazanimSonuclari = kesin
            .SelectMany(v => v.KazanimIdler.Distinct().Select(kid => (KazanimId: kid, Veri: v)))
            .Where(x => kazanimlar.ContainsKey(x.KazanimId))
            .GroupBy(x => x.KazanimId)
            .Select(g =>
            {
                var k = kazanimlar[g.Key];
                return new KazanimBasarisi(
                    k.Id, k.Kod, k.Ders, k.Aciklama,
                    AlinanPuan: g.Sum(x => Math.Clamp(x.Veri.Puan!.Value, 0, x.Veri.MaksimumPuan)),
                    MaksimumPuan: g.Sum(x => x.Veri.MaksimumPuan),
                    SoruSayisi: g.Select(x => x.Veri.SoruId).Distinct().Count(),
                    CevapSayisi: g.Count());
            })
            .OrderBy(k => k.Ders).ThenBy(k => k.Kod)
            .ToList();

        // ---- Öğrenci × kazanım ----
        var ogrenciler = kesin
            .GroupBy(v => new { v.OgrenciId, v.OgrenciAdi })
            .Select(g =>
            {
                var yuzdeler = new Dictionary<int, decimal?>();
                foreach (var k in kazanimSonuclari)
                {
                    var ilgili = g.Where(v => v.KazanimIdler.Contains(k.KazanimId)).ToList();
                    int maks = ilgili.Sum(v => v.MaksimumPuan);
                    yuzdeler[k.KazanimId] = maks == 0
                        ? null
                        : Math.Round(100m * ilgili.Sum(v => Math.Clamp(v.Puan!.Value, 0, v.MaksimumPuan)) / maks, 1);
                }

                int toplamMaks = g.Sum(v => v.MaksimumPuan);
                decimal? genel = toplamMaks == 0
                    ? null
                    : Math.Round(100m * g.Sum(v => Math.Clamp(v.Puan!.Value, 0, v.MaksimumPuan)) / toplamMaks, 1);

                return new OgrenciKazanimSatiri(g.Key.OgrenciId, g.Key.OgrenciAdi, yuzdeler, genel);
            })
            .OrderBy(o => o.OgrenciAdi)
            .ToList();

        return new KazanimRaporu(kazanimSonuclari, ogrenciler, kesin.Count, eksik);
    }

    // %70 ve üstü: kazanıldı · %50 – %70: kısmen · %50 altı: kazanılamadı
    public static string Duzey(decimal? yuzde) => yuzde switch
    {
        null => "Veri yok",
        >= KazanildiEsigi => "Kazanıldı",
        >= KismenEsigi => "Kısmen",
        _ => "Kazanılamadı"
    };

    // Bootstrap renk sınıfı (grafik ve tablo için): yeşil / sarı / kırmızı
    public static string Renk(decimal? yuzde) => yuzde switch
    {
        null => "secondary",
        >= KazanildiEsigi => "success",
        >= KismenEsigi => "warning",
        _ => "danger"
    };

    // YAPAY ZEKÂ YOKKEN RAPOR ÖZETİ (kural tabanlı). Yapay zekâ özeti de bu sayılardan üretilir.
    public static string KuralOzeti(KazanimRaporu rapor)
    {
        if (rapor.BosMu)
            return "Henüz kesinleşmiş sonuç yok; kazanım analizi için öğrencilerin sınavı tamamlaması ve açık uçlu cevapların onaylanması gerekir.";

        var sb = new StringBuilder();
        var sirali = rapor.Kazanimlar.Where(k => k.Yuzde != null).OrderByDescending(k => k.Yuzde).ToList();
        var enIyi = sirali.First();
        var enZayif = sirali.Last();

        sb.Append($"{rapor.Kazanimlar.Count} kazanım {rapor.Ogrenciler.Count} öğrencinin {rapor.KullanilanCevap} kesin cevabıyla analiz edildi. ");
        if (sirali.Count > 1)
            sb.Append($"En başarılı kazanım {enIyi.Kod} (%{enIyi.Yuzde:0.#}), en zayıf kazanım {enZayif.Kod} (%{enZayif.Yuzde:0.#}). ");
        else
            sb.Append($"{enIyi.Kod} kazanımında başarı %{enIyi.Yuzde:0.#}. ");

        var kazanilamayan = sirali.Where(k => k.Yuzde < KismenEsigi).ToList();
        var kismen = sirali.Where(k => k.Yuzde >= KismenEsigi && k.Yuzde < KazanildiEsigi).ToList();

        if (kazanilamayan.Count > 0)
            sb.Append($"Öneri: {string.Join(", ", kazanilamayan.Select(k => k.Kod))} kazanımı sınıfın çoğunluğunca kazanılamadı; " +
                      "bu konular farklı bir yöntemle yeniden işlenmeli ve ek alıştırma verilmeli. ");
        if (kismen.Count > 0)
            sb.Append($"{string.Join(", ", kismen.Select(k => k.Kod))} kısmen kazanıldı; kısa bir tekrar ve pekiştirme yeterli olabilir. ");
        if (kazanilamayan.Count == 0 && kismen.Count == 0)
            sb.Append("Bütün kazanımlar %70'in üzerinde; bir sonraki konuya geçilebilir. ");

        // Az soruyla ölçülen kazanımlar için uyarı (tek soruyla kazanım hakkında kesin yargı yanıltıcı olur)
        var azSorulu = rapor.Kazanimlar.Where(k => k.SoruSayisi == 1).Select(k => k.Kod).ToList();
        if (azSorulu.Count > 0)
            sb.Append($"Not: {string.Join(", ", azSorulu)} tek soruyla ölçüldü, sonuç dikkatli yorumlanmalı. ");

        if (rapor.EksikVeri > 0)
            sb.Append($"{rapor.EksikVeri} cevap henüz onaylanmadığı için hesaba katılmadı.");

        return sb.ToString().Trim();
    }
}
