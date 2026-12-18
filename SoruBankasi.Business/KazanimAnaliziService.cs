using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Bir sınavın kazanım raporu
public record SinavRaporu(
    Sinav Sinav,
    KazanimRaporu Rapor,
    int TeslimEden,
    int Tamamlanan,
    decimal? SinifOrtalamasi,     // Tamamlanan sonuçların toplam puan ortalaması (100 üzerinden)
    int ToplamPuan);

// Öğrencinin kendi sonucu için kazanım raporu (sınıf ortalamasıyla karşılaştırmalı)
public record OgrenciRaporu(Sonuc Sonuc, KazanimRaporu Ogrenci, KazanimRaporu Sinif);

// Öğretmenin bütün sınavlarının özeti
public record SinavOzetSatiri(int SinavId, string Baslik, DateTime Tarih, int TeslimEden, int Tamamlanan, decimal? Ortalama);
public record GenelRapor(KazanimRaporu Rapor, List<SinavOzetSatiri> Sinavlar);

// SONUÇ VE KAZANIM ANALİZİ (12. hafta)
// Veriyi veritabanından toplar, hesabı KazanimHesaplayici'ye bırakır.
// SAHİPLİK: Öğretmen sadece kendi sınavlarının, öğrenci sadece kendi sonucunun raporunu görür.
public class KazanimAnaliziService
{
    private readonly AppDbContext _db;
    private readonly LlmIstemcisi _llm;

    public KazanimAnaliziService(AppDbContext db, LlmIstemcisi llm)
    {
        _db = db;
        _llm = llm;
    }

    public bool LlmAyarliMi => _llm.AyarliMi;

    // ---------------- SINAV RAPORU (sınıf) ----------------
    public async Task<SinavRaporu?> SinavRaporuAsync(int sinavId, int ogretmenId)
    {
        var sinav = await _db.Sinavlar
            .Include(s => s.SinavSorular)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sinavId && s.OgretmenId == ogretmenId);
        if (sinav == null) return null;

        var sonuclar = await _db.Sonuclar
            .Where(s => s.SinavId == sinavId && s.TeslimTarihi != null)
            .Select(s => new { s.Durum, s.ToplamPuan })
            .ToListAsync();

        var tamamlananPuanlar = sonuclar.Where(s => s.Durum == SonucDurumlari.Tamamlandi).Select(s => s.ToplamPuan).ToList();
        decimal? ortalama = tamamlananPuanlar.Count == 0 ? null : Math.Round(tamamlananPuanlar.Average(), 1);

        var rapor = await RaporHesaplaAsync(c => c.Sonuc.SinavId == sinavId);
        return new SinavRaporu(sinav, rapor, sonuclar.Count, tamamlananPuanlar.Count, ortalama, sinav.SinavSorular.Sum(s => s.Puan));
    }

    // ---------------- ÖĞRENCİ RAPORU ----------------
    public async Task<OgrenciRaporu?> OgrenciRaporuAsync(int sonucId, int kullaniciId, bool ogretmenMi)
    {
        var sorgu = _db.Sonuclar.Where(s => s.Id == sonucId && s.TeslimTarihi != null);
        sorgu = ogretmenMi
            ? sorgu.Where(s => s.Sinav.OgretmenId == kullaniciId)
            : sorgu.Where(s => s.OgrenciId == kullaniciId);

        var sonuc = await sorgu
            .Include(s => s.Sinav)
            .Include(s => s.Ogrenci)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (sonuc == null) return null;

        var ogrenci = await RaporHesaplaAsync(c => c.SonucId == sonucId);
        var sinif = await RaporHesaplaAsync(c => c.Sonuc.SinavId == sonuc.SinavId);
        return new OgrenciRaporu(sonuc, ogrenci, sinif);
    }

    // ---------------- GENEL RAPOR (öğretmenin bütün sınavları) ----------------
    public async Task<GenelRapor> GenelRaporAsync(int ogretmenId)
    {
        var sinavlar = await _db.Sinavlar
            .Where(s => s.OgretmenId == ogretmenId)
            .OrderByDescending(s => s.Tarih)
            .Select(s => new { s.Id, s.Baslik, s.Tarih })
            .ToListAsync();

        var sinavIdler = sinavlar.Select(s => s.Id).ToList();
        var sonuclar = await _db.Sonuclar
            .Where(s => sinavIdler.Contains(s.SinavId) && s.TeslimTarihi != null)
            .Select(s => new { s.SinavId, s.Durum, s.ToplamPuan })
            .ToListAsync();

        var satirlar = sinavlar.Select(s =>
        {
            var bu = sonuclar.Where(x => x.SinavId == s.Id).ToList();
            var tamam = bu.Where(x => x.Durum == SonucDurumlari.Tamamlandi).Select(x => x.ToplamPuan).ToList();
            return new SinavOzetSatiri(s.Id, s.Baslik, s.Tarih, bu.Count, tamam.Count,
                tamam.Count == 0 ? null : Math.Round(tamam.Average(), 1));
        }).ToList();

        var rapor = await RaporHesaplaAsync(c => c.Sonuc.Sinav.OgretmenId == ogretmenId);
        return new GenelRapor(rapor, satirlar);
    }

    // ---------------- RAPOR ÖZETİ VE İYİLEŞTİRME ÖNERİSİ (AI) ----------------
    // Yapay zekâya SADECE toplu sayılar gönderilir (kazanım kodu, açıklaması, yüzde). Öğrenci adı GÖNDERİLMEZ (KVKK).
    // API yoksa / hata olursa kural tabanlı özet döner. Dönüş: (metin, yapay zekâ mı?)
    public async Task<(string Metin, bool YapayZeka)> OzetUretAsync(KazanimRaporu rapor, string baslik, int ogretmenId)
    {
        string kural = KazanimHesaplayici.KuralOzeti(rapor);
        if (!_llm.AyarliMi || rapor.BosMu)
            return (kural, false);

        var sb = new StringBuilder();
        sb.AppendLine($"SINAV: {baslik}");
        sb.AppendLine($"Analize giren öğrenci sayısı: {rapor.Ogrenciler.Count}, kesin cevap sayısı: {rapor.KullanilanCevap}, onay bekleyen cevap: {rapor.EksikVeri}");
        sb.AppendLine();
        sb.AppendLine("KAZANIM BAŞARILARI (kod | ders | açıklama | soru sayısı | başarı %):");
        foreach (var k in rapor.Kazanimlar)
            sb.AppendLine($"- {k.Kod} | {k.Ders} | {k.Aciklama} | {k.SoruSayisi} soru | %{k.Yuzde?.ToString("0.#", CultureInfo.InvariantCulture) ?? "-"}");
        sb.AppendLine();
        sb.AppendLine("Öğretmene 3-5 cümlelik bir özet yaz: genel durum, en zayıf kazanımlar ve bunlar için somut " +
                      "öğretim önerileri. Sadece verilen sayılara dayan, sayı uydurma. Düz metin yaz, JSON kullanma.");

        try
        {
            string metin = await _llm.SorAsync(
                "Sen bir ölçme-değerlendirme ve öğretim tasarımı uzmanısın. Öğretmene sınav sonuçlarını yorumlayan kısa, " +
                "somut ve yapıcı bir Türkçe özet yazarsın. Verilmeyen bilgiyi uydurmazsın.",
                sb.ToString(),
                new LlmCagriBilgisi("Kazanım raporu özeti", ogretmenId));

            metin = metin.Trim();
            return metin.Length == 0 ? (kural, false) : (LlmIstemcisi.Kisalt(metin, 3000), true);
        }
        catch
        {
            // Hata AI kullanım günlüğüne zaten yazıldı; kullanıcıya kural tabanlı özet gösterilir
            return (kural, false);
        }
    }

    // ---------------- DIŞA AKTARMA: CSV ----------------
    // Excel'de Türkçe karakterler bozulmasın diye UTF-8 BOM ile yazılır; Türkçe Excel ";" ayırıcıyı bekler.
    public static byte[] CsvOlustur(SinavRaporu sr)
    {
        var tr = new CultureInfo("tr-TR");
        var r = sr.Rapor;
        var sb = new StringBuilder();

        sb.AppendLine(Csv(sr.Sinav.Baslik) + ";Kazanım Raporu");
        sb.AppendLine($"Teslim eden;{sr.TeslimEden};Tamamlanan;{sr.Tamamlanan};Sınıf ortalaması;{sr.SinifOrtalamasi?.ToString("0.#", tr) ?? "-"}");
        if (r.EksikVeri > 0)
            sb.AppendLine($"Not;{r.EksikVeri} cevap onay beklediği için hesaba katılmadı");
        sb.AppendLine();

        sb.AppendLine("Kazanım Kodu;Ders;Açıklama;Soru Sayısı;Alınan Puan;Alınabilecek Puan;Başarı %;Düzey");
        foreach (var k in r.Kazanimlar)
            sb.AppendLine(string.Join(";",
                Csv(k.Kod), Csv(k.Ders), Csv(k.Aciklama), k.SoruSayisi,
                k.AlinanPuan.ToString("0.##", tr), k.MaksimumPuan,
                k.Yuzde?.ToString("0.#", tr) ?? "", KazanimHesaplayici.Duzey(k.Yuzde)));

        sb.AppendLine();
        sb.AppendLine("Öğrenci;" + string.Join(";", r.Kazanimlar.Select(k => Csv(k.Kod))) + ";Genel %");
        foreach (var o in r.Ogrenciler)
            sb.AppendLine(Csv(o.OgrenciAdi) + ";" +
                          string.Join(";", r.Kazanimlar.Select(k => o.KazanimYuzdeleri.GetValueOrDefault(k.KazanimId)?.ToString("0.#", tr) ?? "")) +
                          ";" + (o.GenelYuzde?.ToString("0.#", tr) ?? ""));

        var bom = Encoding.UTF8.GetPreamble();
        var govde = Encoding.UTF8.GetBytes(sb.ToString());
        return bom.Concat(govde).ToArray();
    }

    // CSV alanı: ; " veya satır sonu içeriyorsa tırnak içine alınır.
    // "=" "+" "-" "@" ile başlayan metin Excel'de formül gibi çalışabilir (CSV enjeksiyonu) → başına ' eklenir.
    public static string Csv(string? deger)
    {
        string d = deger ?? string.Empty;
        if (d.Length > 0 && "=+-@".Contains(d[0]))
            d = "'" + d;
        if (d.Contains(';') || d.Contains('"') || d.Contains('\n') || d.Contains('\r'))
            d = "\"" + d.Replace("\"", "\"\"") + "\"";
        return d;
    }

    // ---------------------------------------------------------------------------------
    // Ortak: filtreye uyan TESLİM EDİLMİŞ cevapları toplar, hesabı KazanimHesaplayici yapar
    private async Task<KazanimRaporu> RaporHesaplaAsync(System.Linq.Expressions.Expression<Func<Cevap, bool>> filtre)
    {
        var cevaplar = await _db.Cevaplar
            .Where(c => c.Sonuc.TeslimTarihi != null)
            .Where(filtre)
            .Select(c => new
            {
                c.Sonuc.OgrenciId,
                OgrenciAdi = c.Sonuc.Ogrenci.AdSoyad,
                c.SoruId,
                c.Sonuc.SinavId,
                c.Puan
            })
            .ToListAsync();

        if (cevaplar.Count == 0)
            return new KazanimRaporu(new(), new(), 0, 0);

        var soruIdler = cevaplar.Select(c => c.SoruId).Distinct().ToList();
        var sinavIdler = cevaplar.Select(c => c.SinavId).Distinct().ToList();

        var etiketler = await _db.SoruKazanimlar
            .Where(sk => soruIdler.Contains(sk.SoruId))
            .Select(sk => new { sk.SoruId, sk.KazanimId })
            .ToListAsync();
        var soruKazanimlari = etiketler
            .GroupBy(x => x.SoruId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g.Select(x => x.KazanimId).ToList());

        var kazanimIdler = etiketler.Select(x => x.KazanimId).Distinct().ToList();
        var kazanimlar = await _db.Kazanimlar
            .Where(k => kazanimIdler.Contains(k.Id))
            .AsNoTracking()
            .ToDictionaryAsync(k => k.Id);

        var puanlar = await _db.SinavSorular
            .Where(ss => sinavIdler.Contains(ss.SinavId))
            .Select(ss => new { ss.SinavId, ss.SoruId, ss.Puan })
            .ToListAsync();
        var maksimum = puanlar.ToDictionary(p => (p.SinavId, p.SoruId), p => p.Puan);

        var veriler = cevaplar.Select(c => new KazanimCevapVerisi(
            c.OgrenciId, c.OgrenciAdi, c.SoruId,
            soruKazanimlari.GetValueOrDefault(c.SoruId) ?? Array.Empty<int>(),
            c.Puan,
            maksimum.GetValueOrDefault((c.SinavId, c.SoruId))));

        return KazanimHesaplayici.Hesapla(veriler, kazanimlar);
    }
}
