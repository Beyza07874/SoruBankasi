using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Sınav oluşturma formunun verisi
public class SinavFormu
{
    public string? Baslik { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Today.AddDays(7).AddHours(10);
    public int SureDk { get; set; } = 40;

    public List<int>? KazanimIdler { get; set; } = new();

    // "Hepsi", "CoktanSecmeli" veya "AcikUclu"
    public string? Tip { get; set; } = "Hepsi";

    // Zorluk dağılımı (kaç kolay, kaç orta, kaç zor)
    public int Kolay { get; set; } = 3;
    public int Orta { get; set; } = 3;
    public int Zor { get; set; } = 2;

    // Boş bırakılırsa rastgele bir tohum üretilir
    public int? Tohum { get; set; }
}

// Sınav formunda yardımcı tablo: her kazanımda hangi zorlukta kaç soru var
public record HavuzSatiri(int KazanimId, string Kod, string Ders, string Aciklama, int Kolay, int Orta, int Zor);

// OTOMATİK SINAV OLUŞTURUCU (7. hafta) — soru bankasıyla entegre çalışır
public class SinavService
{
    public const int EnFazlaSoru = 50;

    private readonly AppDbContext _db;

    public SinavService(AppDbContext db)
    {
        _db = db;
    }

    // Öğretmenin soru havuzunun kazanım × zorluk özeti
    public async Task<List<HavuzSatiri>> HavuzOzetiAsync(int ogretmenId)
    {
        var sayilar = await _db.SoruKazanimlar
            .Where(sk => sk.Soru.OgretmenId == ogretmenId)
            .Select(sk => new { sk.KazanimId, sk.Soru.Zorluk })
            .GroupBy(x => new { x.KazanimId, x.Zorluk })
            .Select(g => new { g.Key.KazanimId, g.Key.Zorluk, Sayi = g.Count() })
            .ToListAsync();

        var kazanimlar = await _db.Kazanimlar.OrderBy(k => k.Ders).ThenBy(k => k.Kod).ToListAsync();

        int Say(int kazanimId, int zorluk) =>
            sayilar.Where(x => x.KazanimId == kazanimId && x.Zorluk == zorluk).Sum(x => x.Sayi);

        return kazanimlar
            .Select(k => new HavuzSatiri(k.Id, k.Kod, k.Ders, k.Aciklama, Say(k.Id, 1), Say(k.Id, 2), Say(k.Id, 3)))
            .ToList();
    }

    // ---------------- SINAV OLUŞTUR ----------------
    // Başarılıysa (sınavId, null), hata varsa (null, mesaj) döner.
    public async Task<(int? SinavId, string? Hata)> OlusturAsync(SinavFormu form, int ogretmenId)
    {
        // --- Doğrulama ---
        string baslik = (form.Baslik ?? "").Trim();
        if (baslik.Length < 3 || baslik.Length > 200)
            return (null, "Sınav başlığı 3-200 karakter olmalı.");
        if (form.SureDk < 1 || form.SureDk > 300)
            return (null, "Süre 1-300 dakika arasında olmalı.");
        if (form.Tarih == default)
            return (null, "Sınav tarihini girin.");
        if (form.Kolay < 0 || form.Orta < 0 || form.Zor < 0)
            return (null, "Soru adetleri negatif olamaz.");

        int toplam = form.Kolay + form.Orta + form.Zor;
        if (toplam == 0)
            return (null, "En az 1 soru isteyin.");
        if (toplam > EnFazlaSoru)
            return (null, $"Bir sınavda en fazla {EnFazlaSoru} soru olabilir.");

        var kazanimIdler = (form.KazanimIdler ?? new()).Distinct().ToList();
        if (kazanimIdler.Count == 0)
            return (null, "En az bir kazanım seçin.");

        string tip = form.Tip ?? "Hepsi";
        if (tip != "Hepsi" && !SoruTipleri.Tumu.Contains(tip))
            return (null, "Geçersiz soru türü.");

        // --- Soru havuzu: öğretmenin kendi soruları, seçilen kazanımlardan en az birini ölçenler ---
        var sorgu = _db.Sorular
            .Where(s => s.OgretmenId == ogretmenId
                     && s.SoruKazanimlar.Any(sk => kazanimIdler.Contains(sk.KazanimId)));
        if (tip != "Hepsi")
            sorgu = sorgu.Where(s => s.Tip == tip);

        var havuz = await sorgu
            .Include(s => s.SoruKazanimlar)
            .OrderBy(s => s.Id)
            .ToListAsync();

        // --- Seçim algoritması ---
        int tohum = form.Tohum ?? Random.Shared.Next(1, 1_000_000);
        var (secilenler, hata) = SoruSecici.Sec(havuz, kazanimIdler, form.Kolay, form.Orta, form.Zor, tohum);
        if (hata != null) return (null, hata);

        var puanlar = SoruSecici.PuanlariDagit(secilenler.Count);

        var sinav = new Sinav
        {
            OgretmenId = ogretmenId,
            Baslik = baslik,
            Tarih = form.Tarih,
            SureDk = form.SureDk,
            Tohum = tohum,
            SinavSorular = secilenler.Select((s, i) => new SinavSoru
            {
                SoruId = s.Id,
                SiraNo = i + 1,
                Puan = puanlar[i]
            }).ToList()
        };

        // Sınav ve soruları tek SaveChanges ile (tek işlemde) kaydedilir
        _db.Sinavlar.Add(sinav);
        await _db.SaveChangesAsync();
        return (sinav.Id, null);
    }

    public Task<List<Sinav>> ListeleAsync(int ogretmenId)
    {
        return _db.Sinavlar
            .Where(s => s.OgretmenId == ogretmenId)
            .Include(s => s.SinavSorular)
            .OrderByDescending(s => s.Tarih)
            .ToListAsync();
    }

    // Sınav kâğıdı: sorular, şıklar ve kazanımlarıyla birlikte
    public Task<Sinav?> DetayAsync(int id, int ogretmenId)
    {
        return _db.Sinavlar
            .Where(s => s.Id == id && s.OgretmenId == ogretmenId)
            .Include(s => s.SinavSorular).ThenInclude(ss => ss.Soru).ThenInclude(so => so.Secenekler)
            .Include(s => s.SinavSorular).ThenInclude(ss => ss.Soru).ThenInclude(so => so.SoruKazanimlar).ThenInclude(sk => sk.Kazanim)
            .AsSplitQuery()
            .FirstOrDefaultAsync();
    }

    public async Task<string?> SilAsync(int id, int ogretmenId)
    {
        var sinav = await _db.Sinavlar.FirstOrDefaultAsync(s => s.Id == id && s.OgretmenId == ogretmenId);
        if (sinav == null) return "Sınav bulunamadı.";

        if (await _db.Sonuclar.AnyAsync(s => s.SinavId == id))
            return "Bu sınava girmiş öğrenciler var, silinemez.";

        // SinavSoru kayıtları Cascade ile silinir; sorular bankada kalır
        _db.Sinavlar.Remove(sinav);
        await _db.SaveChangesAsync();
        return null;
    }
}
