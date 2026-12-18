using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// İnceleme ekranının verisi: cevap + sorunun sınavdaki puanı + anahtar noktalar
public record CevapIncelemesi(Cevap Cevap, int MaksimumPuan, List<string> AnahtarNoktalar);

// 11. hafta – toplu değerlendirme ekranında bir grup: aynı sınavdaki aynı sorunun bütün bekleyen cevapları.
// Aynı soruya verilen cevapları alt alta görmek öğretmenin işini hızlandırır ve puanlamayı tutarlı yapar.
public record TopluGrup(Sinav Sinav, Soru Soru, int MaksimumPuan, List<string> AnahtarNoktalar, List<Cevap> Cevaplar);

// Toplu ekrandaki sınav filtresi için: sınav + bekleyen cevap sayısı
public record BekleyenSinav(int SinavId, string Baslik, int BekleyenSayisi);

// ÖĞRETMEN ONAY AKIŞI (10. hafta) — "insan onayı" (human-in-the-loop)
// AI önerisi Cevap.AiOnPuan'da durur; öğretmen onaylayınca kesin puan Cevap.Puan'a yazılır.
// SAHİPLİK: Öğretmen sadece KENDİ sınavlarındaki cevapları görür ve onaylar.
public class DegerlendirmeService
{
    private readonly AppDbContext _db;
    private readonly AcikUcluDegerlendirmeService _ai;

    public DegerlendirmeService(AppDbContext db, AcikUcluDegerlendirmeService ai)
    {
        _db = db;
        _ai = ai;
    }

    // Teslimden hemen sonra: bir sonuçtaki dolu açık uçlu cevapları AI ile ön değerlendir.
    // Cevaplar bundan ÖNCE kaydedildiği için burada hata olsa bile cevap kaybolmaz.
    public async Task SonucIcinOnDegerlendirmeAsync(int sonucId)
    {
        var sonuc = await _db.Sonuclar
            .Include(s => s.Cevaplar).ThenInclude(c => c.Soru)
            .Include(s => s.Sinav).ThenInclude(si => si.SinavSorular)
            .FirstOrDefaultAsync(s => s.Id == sonucId);
        if (sonuc == null) return;

        foreach (var cevap in sonuc.Cevaplar.Where(c => c.Soru.Tip == SoruTipleri.AcikUclu && c.Puan == null))
        {
            int maks = sonuc.Sinav.SinavSorular.FirstOrDefault(ss => ss.SoruId == cevap.SoruId)?.Puan ?? 0;
            try
            {
                await _ai.DegerlendirAsync(cevap, maks, sonuc.Sinav.OgretmenId);
            }
            catch (Exception ex)
            {
                // AI servisi içinde yakalanmayan beklenmedik bir hata: öğretmene not düş, devam et
                cevap.AiUyari = "Ön değerlendirme yapılamadı: " + (ex.Message.Length > 900 ? ex.Message[..900] : ex.Message);
                await _db.SaveChangesAsync();
            }
        }
    }

    // Onay bekleyen (veya tümü) açık uçlu cevaplar
    public Task<List<Cevap>> ListeleAsync(int ogretmenId, bool tumu)
    {
        var sorgu = _db.Cevaplar
            .Where(c => c.Soru.Tip == SoruTipleri.AcikUclu
                     && c.Sonuc.TeslimTarihi != null
                     && c.Sonuc.Sinav.OgretmenId == ogretmenId
                     && c.VerilenCevap != "");

        if (!tumu)
            sorgu = sorgu.Where(c => !c.OgretmenOnayladi);

        return sorgu
            .Include(c => c.Soru)
            .Include(c => c.Sonuc).ThenInclude(s => s.Ogrenci)
            .Include(c => c.Sonuc).ThenInclude(s => s.Sinav)
            .OrderBy(c => c.OgretmenOnayladi)
            .ThenBy(c => c.Sonuc.TeslimTarihi)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<CevapIncelemesi?> IncelemeAsync(int cevapId, int ogretmenId)
    {
        var cevap = await _db.Cevaplar
            .Where(c => c.Id == cevapId && c.Sonuc.Sinav.OgretmenId == ogretmenId && c.Soru.Tip == SoruTipleri.AcikUclu)
            .Include(c => c.Soru)
            .Include(c => c.Sonuc).ThenInclude(s => s.Ogrenci)
            .Include(c => c.Sonuc).ThenInclude(s => s.Sinav)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (cevap == null) return null;

        int maks = await MaksimumPuanAsync(cevap.Sonuc.SinavId, cevap.SoruId);
        return new CevapIncelemesi(cevap, maks, AnahtarNoktaPuanlayici.Ayir(cevap.Soru.AnahtarNoktalar));
    }

    // Öğretmen kararı: kesin puan yazılır, sonucun toplamı ve durumu yeniden hesaplanır.
    public async Task<string?> OnaylaAsync(int cevapId, int ogretmenId, decimal puan, string? ogretmenNotu)
    {
        var cevap = await _db.Cevaplar
            .Where(c => c.Id == cevapId && c.Sonuc.Sinav.OgretmenId == ogretmenId && c.Soru.Tip == SoruTipleri.AcikUclu)
            .Include(c => c.Sonuc).ThenInclude(s => s.Cevaplar)
            .FirstOrDefaultAsync();
        if (cevap == null) return "Cevap bulunamadı.";
        if (cevap.Sonuc.TeslimTarihi == null) return "Sınav henüz teslim edilmemiş.";

        int maks = await MaksimumPuanAsync(cevap.Sonuc.SinavId, cevap.SoruId);
        if (puan < 0 || puan > maks)
            return $"Puan 0 ile {maks} arasında olmalı.";

        string? notMetni = string.IsNullOrWhiteSpace(ogretmenNotu) ? null : ogretmenNotu.Trim();
        if (notMetni != null && notMetni.Length > 1000)
            return "Not en fazla 1000 karakter olabilir.";

        cevap.Puan = Math.Round(puan, 2);
        cevap.OgretmenOnayladi = true;
        cevap.OgretmenNotu = notMetni;
        cevap.OnayTarihi = DateTime.Now;

        SinavUygulamaService.SonucuGuncelle(cevap.Sonuc);
        await _db.SaveChangesAsync();
        return null;
    }

    // Anahtar noktalar düzeltildiyse vb. (onaydan önce) AI'ya yeniden sor
    public async Task<string?> YenidenDegerlendirAsync(int cevapId, int ogretmenId)
    {
        var cevap = await _db.Cevaplar
            .Where(c => c.Id == cevapId && c.Sonuc.Sinav.OgretmenId == ogretmenId && c.Soru.Tip == SoruTipleri.AcikUclu)
            .Include(c => c.Soru)
            .Include(c => c.Sonuc)
            .FirstOrDefaultAsync();
        if (cevap == null) return "Cevap bulunamadı.";
        if (cevap.OgretmenOnayladi) return "Onaylanmış bir cevap yeniden değerlendirilemez.";

        int maks = await MaksimumPuanAsync(cevap.Sonuc.SinavId, cevap.SoruId);
        await _ai.DegerlendirAsync(cevap, maks, ogretmenId);
        return null;
    }

    // ---------------------------------------------------------------------------------
    // 11. HAFTA: YARI OTOMATİK (TOPLU) DEĞERLENDİRME
    // ---------------------------------------------------------------------------------
    // "Yarı otomatik" = AI her cevap için puan ÖNERİR, öğretmen bir tabloda hepsini görür,
    // gerekirse puanı değiştirir ve seçtiklerini TEK TIKLA onaylar. Onaysız hiçbir puan kesinleşmez.

    // Öğretmenin onay bekleyen cevapları, (sınav, soru) çiftine göre gruplanmış
    public async Task<List<TopluGrup>> TopluListeAsync(int ogretmenId, int? sinavId)
    {
        var sorgu = BekleyenCevaplar(ogretmenId);
        if (sinavId != null)
            sorgu = sorgu.Where(c => c.Sonuc.SinavId == sinavId);

        var cevaplar = await sorgu
            .Include(c => c.Soru)
            .Include(c => c.Sonuc).ThenInclude(s => s.Ogrenci)
            .Include(c => c.Sonuc).ThenInclude(s => s.Sinav)
            .AsNoTracking()
            .ToListAsync();

        // Her (sınav, soru) için sorunun o sınavdaki puanı
        var sinavIdler = cevaplar.Select(c => c.Sonuc.SinavId).Distinct().ToList();
        var puanlar = await _db.SinavSorular
            .Where(ss => sinavIdler.Contains(ss.SinavId))
            .Select(ss => new { ss.SinavId, ss.SoruId, ss.Puan })
            .ToListAsync();

        return cevaplar
            .GroupBy(c => new { c.Sonuc.SinavId, c.SoruId })
            .Select(g =>
            {
                var ilk = g.First();
                int maks = puanlar.FirstOrDefault(p => p.SinavId == g.Key.SinavId && p.SoruId == g.Key.SoruId)?.Puan ?? 0;
                return new TopluGrup(ilk.Sonuc.Sinav, ilk.Soru, maks,
                    AnahtarNoktaPuanlayici.Ayir(ilk.Soru.AnahtarNoktalar),
                    g.OrderBy(c => c.Sonuc.Ogrenci.AdSoyad).ToList());
            })
            .OrderBy(g => g.Sinav.Baslik)
            .ThenBy(g => g.Soru.Id)
            .ToList();
    }

    // Filtre listesi: bekleyen cevabı olan sınavlar
    public async Task<List<BekleyenSinav>> BekleyenSinavlarAsync(int ogretmenId)
    {
        var satirlar = await BekleyenCevaplar(ogretmenId)
            .Select(c => new { c.Sonuc.SinavId, c.Sonuc.Sinav.Baslik })
            .ToListAsync();

        return satirlar
            .GroupBy(x => new { x.SinavId, x.Baslik })
            .Select(g => new BekleyenSinav(g.Key.SinavId, g.Key.Baslik, g.Count()))
            .OrderBy(x => x.Baslik)
            .ToList();
    }

    // Seçilen cevapları toplu onaylar.
    // puanlar:    CevapId → öğretmenin tablodaki kutuya yazdığı puan (varsayılan = AI önerisi)
    // secilenler: onay kutusu işaretli CevapId'ler
    // Hepsi TEK SaveChanges ile kaydedilir (tek işlem). Hatalı satır varsa o satır atlanır, diğerleri kaydedilir.
    public async Task<(int Onaylanan, List<string> Hatalar)> TopluOnaylaAsync(
        int ogretmenId, Dictionary<int, int> puanlar, List<int> secilenler)
    {
        var hatalar = new List<string>();
        var idler = secilenler.Distinct().ToList();
        if (idler.Count == 0)
            return (0, new List<string> { "Onaylanacak cevap seçilmedi." });

        // SAHİPLİK: sadece bu öğretmenin sınavlarındaki, teslim edilmiş açık uçlu cevaplar
        var cevaplar = await _db.Cevaplar
            .Where(c => idler.Contains(c.Id)
                     && c.Sonuc.Sinav.OgretmenId == ogretmenId
                     && c.Soru.Tip == SoruTipleri.AcikUclu
                     && c.Sonuc.TeslimTarihi != null)
            .Include(c => c.Sonuc).ThenInclude(s => s.Cevaplar)
            .Include(c => c.Sonuc).ThenInclude(s => s.Ogrenci)
            .ToListAsync();

        var sinavIdler = cevaplar.Select(c => c.Sonuc.SinavId).Distinct().ToList();
        var maksimumlar = await _db.SinavSorular
            .Where(ss => sinavIdler.Contains(ss.SinavId))
            .Select(ss => new { ss.SinavId, ss.SoruId, ss.Puan })
            .ToListAsync();

        int onaylanan = 0;
        var simdi = DateTime.Now;
        foreach (var cevap in cevaplar)
        {
            string kim = cevap.Sonuc.Ogrenci.AdSoyad;
            if (cevap.OgretmenOnayladi)
                continue;   // Zaten onaylanmış (ör. iki sekmede aynı anda onaylandı) → dokunma

            if (!puanlar.TryGetValue(cevap.Id, out int puan))
            {
                hatalar.Add($"{kim}: puan girilmedi, atlandı.");
                continue;
            }

            int maks = maksimumlar.FirstOrDefault(m => m.SinavId == cevap.Sonuc.SinavId && m.SoruId == cevap.SoruId)?.Puan ?? 0;
            if (puan < 0 || puan > maks)
            {
                hatalar.Add($"{kim}: puan 0 ile {maks} arasında olmalı, atlandı.");
                continue;
            }

            cevap.Puan = puan;
            cevap.OgretmenOnayladi = true;
            cevap.TopluOnay = true;
            cevap.OgretmenNotu = string.IsNullOrWhiteSpace(cevap.AiGeriBildirim)
                ? null
                : LlmIstemcisi.Kisalt(cevap.AiGeriBildirim, 1000);
            cevap.OnayTarihi = simdi;
            onaylanan++;
        }

        int bulunamayan = idler.Count - cevaplar.Count;
        if (bulunamayan > 0)
            hatalar.Add($"{bulunamayan} cevap bulunamadı (silinmiş ya da size ait değil).");

        // Etkilenen her sonucun toplamı ve durumu yeniden hesaplanır
        foreach (var sonuc in cevaplar.Select(c => c.Sonuc).Distinct())
            SinavUygulamaService.SonucuGuncelle(sonuc);

        await _db.SaveChangesAsync();
        return (onaylanan, hatalar);
    }

    // Onay bekleyen açık uçlu cevaplar (boş cevaplar zaten 0 puanla kesinleştiği için gelmez)
    private IQueryable<Cevap> BekleyenCevaplar(int ogretmenId) =>
        _db.Cevaplar.Where(c => c.Soru.Tip == SoruTipleri.AcikUclu
                             && c.Sonuc.TeslimTarihi != null
                             && c.Sonuc.Sinav.OgretmenId == ogretmenId
                             && c.VerilenCevap != ""
                             && !c.OgretmenOnayladi);

    // AI kullanım günlüğü (son kayıtlar).
    // Her öğretmen sadece KENDİ işlemlerinin kayıtlarını görür (başka öğretmenin öğrencilerinin cevapları görünmesin).
    // OgretmenId alanı 11. haftada eklendi; daha eski kayıtlar cevabın sınavından bulunur.
    public Task<List<AiKullanimKaydi>> GunlukAsync(int ogretmenId, int adet = 100)
    {
        return _db.AiKullanimKayitlari
            .Where(k => k.OgretmenId == ogretmenId
                     || (k.OgretmenId == null && k.CevapId != null
                         && _db.Cevaplar.Any(c => c.Id == k.CevapId && c.Sonuc.Sinav.OgretmenId == ogretmenId)))
            .OrderByDescending(k => k.Id)
            .Take(adet)
            .AsNoTracking()
            .ToListAsync();
    }

    private async Task<int> MaksimumPuanAsync(int sinavId, int soruId)
    {
        return await _db.SinavSorular
            .Where(ss => ss.SinavId == sinavId && ss.SoruId == soruId)
            .Select(ss => ss.Puan)
            .FirstOrDefaultAsync();
    }
}
