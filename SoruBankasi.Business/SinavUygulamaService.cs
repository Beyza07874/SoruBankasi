using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Öğrencinin "Sınavlarım" listesindeki bir satır
public record OgrenciSinavSatiri(Sinav Sinav, int SoruSayisi, Sonuc? Sonuc);

// SINAV UYGULAMA (9. hafta): öğrencinin sınava girmesi, cevapların kaydı, sonuç
//
// Veri modeli: SONUC = bir öğrencinin bir sınavdaki kaydı (SinavId + OgrenciId benzersiz → tek giriş hakkı)
//              CEVAP = o kayıttaki her sorunun cevabı
public class SinavUygulamaService
{
    public const int AcikUcluEnFazlaKarakter = 4000;

    // Süre bittikten sonra internet gecikmesi vb. için tanınan ek süre
    public static readonly TimeSpan TeslimToleransi = TimeSpan.FromMinutes(2);

    private readonly AppDbContext _db;

    public SinavUygulamaService(AppDbContext db)
    {
        _db = db;
    }

    // ---------------- ÖĞRENCİ: SINAVLARIM ----------------
    public async Task<List<OgrenciSinavSatiri>> OgrenciSinavlariAsync(int ogrenciId)
    {
        var sinavlar = await _db.Sinavlar
            .Include(s => s.SinavSorular)
            .Where(s => s.SinavSorular.Any())
            .OrderByDescending(s => s.Tarih)
            .AsNoTracking()
            .ToListAsync();

        var sonuclar = await _db.Sonuclar
            .Where(s => s.OgrenciId == ogrenciId)
            .AsNoTracking()
            .ToDictionaryAsync(s => s.SinavId);

        return sinavlar
            .Select(s => new OgrenciSinavSatiri(s, s.SinavSorular.Count, sonuclar.GetValueOrDefault(s.Id)))
            .ToList();
    }

    // ---------------- SINAVI BAŞLAT ----------------
    // Öğrencinin bu sınavda kaydı varsa onu döndürür (sayfayı yenileyince yeni kayıt açılmaz), yoksa oluşturur.
    public async Task<(int? SonucId, string? Hata)> BaslatAsync(int sinavId, int ogrenciId)
    {
        var mevcut = await _db.Sonuclar.FirstOrDefaultAsync(s => s.SinavId == sinavId && s.OgrenciId == ogrenciId);
        if (mevcut != null) return (mevcut.Id, null);

        bool sinavVar = await _db.Sinavlar.AnyAsync(s => s.Id == sinavId && s.SinavSorular.Any());
        if (!sinavVar) return (null, "Sınav bulunamadı.");

        var sonuc = new Sonuc
        {
            SinavId = sinavId,
            OgrenciId = ogrenciId,
            BaslangicTarihi = DateTime.Now,
            Durum = SonucDurumlari.DevamEdiyor,
            ToplamPuan = 0
        };
        _db.Sonuclar.Add(sonuc);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Aynı anda iki kez "Başlat"a basıldıysa benzersiz indeks ikinci kaydı engeller → var olanı kullan
            _db.Entry(sonuc).State = EntityState.Detached;
            var ilk = await _db.Sonuclar.FirstAsync(s => s.SinavId == sinavId && s.OgrenciId == ogrenciId);
            return (ilk.Id, null);
        }

        return (sonuc.Id, null);
    }

    // ---------------- SINAV KÂĞIDI (çözme ekranı) ----------------
    // Sadece kaydın sahibi öğrenci görebilir.
    public Task<Sonuc?> CozumAsync(int sonucId, int ogrenciId)
    {
        return _db.Sonuclar
            .Where(s => s.Id == sonucId && s.OgrenciId == ogrenciId)
            .Include(s => s.Sinav).ThenInclude(si => si.SinavSorular).ThenInclude(ss => ss.Soru).ThenInclude(so => so.Secenekler)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public static DateTime BitisZamani(Sonuc sonuc) => sonuc.BaslangicTarihi.AddMinutes(sonuc.Sinav.SureDk);

    // ---------------- TESLİM ET (cevapların kaydı) ----------------
    // secimler:     SoruId → seçilen SecenekId (çoktan seçmeli)
    // acikCevaplar: SoruId → yazılan metin (açık uçlu)
    // Bütün cevaplar ve sonucun güncellenmesi TEK SaveChanges ile kaydedilir = tek işlem (transaction):
    // ya hepsi kaydedilir ya hiçbiri.
    // Dönüş: (Hata, GecTeslim). Hata null ise kayıt başarılı. GecTeslim = süre + tolerans aşıldı (yine de kaydedilir, öğretmene gösterilir).
    public async Task<(string? Hata, bool GecTeslim)> TeslimEtAsync(
        int sonucId, int ogrenciId, Dictionary<int, int> secimler, Dictionary<int, string> acikCevaplar)
    {
        var sonuc = await _db.Sonuclar
            .Where(s => s.Id == sonucId && s.OgrenciId == ogrenciId)
            .Include(s => s.Cevaplar)
            .Include(s => s.Sinav).ThenInclude(si => si.SinavSorular).ThenInclude(ss => ss.Soru).ThenInclude(so => so.Secenekler)
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        if (sonuc == null) return ("Sınav kaydı bulunamadı.", false);
        if (sonuc.TeslimTarihi != null) return ("Bu sınav zaten teslim edilmiş.", false);   // Çift teslim / geri tuşu koruması

        var simdi = DateTime.Now;
        bool gecTeslim = simdi > BitisZamani(sonuc) + TeslimToleransi;

        foreach (var ss in sonuc.Sinav.SinavSorular.OrderBy(x => x.SiraNo))
        {
            var cevap = new Cevap { SoruId = ss.SoruId, VerilenCevap = string.Empty };

            if (ss.Soru.Tip == SoruTipleri.CoktanSecmeli)
            {
                // Sadece BU sorunun şıklarından biri kabul edilir (form elle değiştirilirse boş sayılır)
                Secenek? secilen = null;
                if (secimler.TryGetValue(ss.SoruId, out int secenekId))
                    secilen = ss.Soru.Secenekler.FirstOrDefault(x => x.Id == secenekId);

                cevap.SecenekId = secilen?.Id;
                cevap.Puan = secilen?.DogruMu == true ? ss.Puan : 0;
            }
            else
            {
                acikCevaplar.TryGetValue(ss.SoruId, out string? metin);
                metin = (metin ?? string.Empty).Trim();
                if (metin.Length > AcikUcluEnFazlaKarakter)
                    metin = metin.Substring(0, AcikUcluEnFazlaKarakter);

                cevap.VerilenCevap = metin;
                // Boş açık uçlu = kesin 0. Dolu ise puan öğretmen onaylayana kadar BOŞ (null) kalır.
                cevap.Puan = metin.Length == 0 ? 0 : null;
            }

            // Boş bırakılan sorular da kaydedilir ("cevap kaydını atlamak" hatası olmasın)
            sonuc.Cevaplar.Add(cevap);
        }

        sonuc.TeslimTarihi = simdi;
        SonucuGuncelle(sonuc);

        await _db.SaveChangesAsync();
        return (null, gecTeslim);
    }

    // Toplam puanı ve durumu cevaplardan yeniden hesaplar. (Sonuc.Cevaplar yüklü olmalı)
    // Kural: Puanı kesinleşmemiş (null) bir cevap varsa sonuç "OnayBekliyor"dur → AI puanı asla tek başına not olmaz.
    public static void SonucuGuncelle(Sonuc sonuc)
    {
        sonuc.ToplamPuan = sonuc.Cevaplar.Sum(c => c.Puan ?? 0);

        if (sonuc.TeslimTarihi == null)
            sonuc.Durum = SonucDurumlari.DevamEdiyor;
        else if (sonuc.Cevaplar.Any(c => c.Puan == null))
            sonuc.Durum = SonucDurumlari.OnayBekliyor;
        else
            sonuc.Durum = SonucDurumlari.Tamamlandi;
    }

    // ---------------- SONUÇ SAYFASI ----------------
    // Öğrenci sadece kendi sonucunu, öğretmen sadece KENDİ sınavlarının sonuçlarını görebilir.
    public Task<Sonuc?> SonucGetirAsync(int sonucId, int kullaniciId, bool ogretmenMi)
    {
        var sorgu = _db.Sonuclar.Where(s => s.Id == sonucId);
        sorgu = ogretmenMi
            ? sorgu.Where(s => s.Sinav.OgretmenId == kullaniciId)
            : sorgu.Where(s => s.OgrenciId == kullaniciId);

        return sorgu
            .Include(s => s.Ogrenci)
            .Include(s => s.Cevaplar)
            .Include(s => s.Sinav).ThenInclude(si => si.SinavSorular).ThenInclude(ss => ss.Soru).ThenInclude(so => so.Secenekler)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    // ---------------- ÖĞRETMEN: BİR SINAVIN SONUÇLARI ----------------
    public async Task<(Sinav? Sinav, List<Sonuc> Sonuclar)> SinavSonuclariAsync(int sinavId, int ogretmenId)
    {
        var sinav = await _db.Sinavlar
            .Include(s => s.SinavSorular)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sinavId && s.OgretmenId == ogretmenId);
        if (sinav == null) return (null, new List<Sonuc>());

        var sonuclar = await _db.Sonuclar
            .Where(s => s.SinavId == sinavId)
            .Include(s => s.Ogrenci)
            .OrderBy(s => s.Ogrenci.AdSoyad)
            .AsNoTracking()
            .ToListAsync();

        return (sinav, sonuclar);
    }
}
