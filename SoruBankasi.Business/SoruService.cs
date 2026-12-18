using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Soru bankasında arama/filtreleme kriterleri (boş olanlar uygulanmaz)
public class SoruFiltre
{
    public int? KazanimId { get; set; }
    public string? Ders { get; set; }
    public string? Tip { get; set; }
    public int? Zorluk { get; set; }
    public string? Arama { get; set; }
}

// Soru ekleme / düzenleme formunun verisi
// Alanlar bilerek "boş olabilir" (?) tanımlandı: kontrolü iş katmanı yapar, mesajlar Türkçe olur.
public class SoruFormu
{
    public int Id { get; set; }
    public string? Metin { get; set; }
    public string? Tip { get; set; } = SoruTipleri.CoktanSecmeli;
    public int Zorluk { get; set; } = 1;
    public string? AnahtarNoktalar { get; set; }

    // Seçilen kazanımlar (N-N: birden fazla olabilir)
    public List<int>? KazanimIdler { get; set; } = new();

    // A-E şıkları (boş bırakılanlar kaydedilmez) ve doğru şıkkın sırası (0 = A)
    public List<string?>? Siklar { get; set; } = new() { "", "", "", "", "" };
    public int? DogruSik { get; set; }
}

// SORU BANKASI (6. hafta): soru CRUD, kazanım etiketleme, filtreleme
// SAHİPLİK: Her öğretmen sadece kendi sorularını görür, düzenler, siler.
public class SoruService
{
    public const int EnFazlaSik = 5;

    private readonly AppDbContext _db;

    public SoruService(AppDbContext db)
    {
        _db = db;
    }

    // ---------------- LİSTELE + FİLTRELE ----------------
    // Filtreler birbirine VE (AND) ile eklenir. Sorgu veritabanında tek seferde çalışır.
    public Task<List<Soru>> ListeleAsync(int ogretmenId, SoruFiltre filtre)
    {
        var sorgu = _db.Sorular
            .Where(s => s.OgretmenId == ogretmenId);

        // N-N üzerinden filtre: sorunun etiketlerinden BİRİ bu kazanımsa
        if (filtre.KazanimId != null)
            sorgu = sorgu.Where(s => s.SoruKazanimlar.Any(sk => sk.KazanimId == filtre.KazanimId));

        if (!string.IsNullOrWhiteSpace(filtre.Ders))
            sorgu = sorgu.Where(s => s.SoruKazanimlar.Any(sk => sk.Kazanim.Ders == filtre.Ders));

        if (!string.IsNullOrWhiteSpace(filtre.Tip))
            sorgu = sorgu.Where(s => s.Tip == filtre.Tip);

        if (filtre.Zorluk != null)
            sorgu = sorgu.Where(s => s.Zorluk == filtre.Zorluk);

        if (!string.IsNullOrWhiteSpace(filtre.Arama))
            sorgu = sorgu.Where(s => s.Metin.Contains(filtre.Arama));

        return sorgu
            .Include(s => s.SoruKazanimlar).ThenInclude(sk => sk.Kazanim)
            .Include(s => s.Secenekler)
            .Include(s => s.SinavSorular)
            .OrderByDescending(s => s.Id)
            .AsSplitQuery()
            .ToListAsync();
    }

    // Düzenleme formunu doldurmak için
    public async Task<SoruFormu?> FormuGetirAsync(int id, int ogretmenId)
    {
        var soru = await _db.Sorular
            .Include(s => s.SoruKazanimlar)
            .Include(s => s.Secenekler)
            .FirstOrDefaultAsync(s => s.Id == id && s.OgretmenId == ogretmenId);
        if (soru == null) return null;

        var siklar = soru.Secenekler.OrderBy(x => x.Id).ToList();
        var form = new SoruFormu
        {
            Id = soru.Id,
            Metin = soru.Metin,
            Tip = soru.Tip,
            Zorluk = soru.Zorluk,
            AnahtarNoktalar = soru.AnahtarNoktalar,
            KazanimIdler = soru.SoruKazanimlar.Select(sk => sk.KazanimId).ToList(),
            Siklar = new List<string?>(),
            DogruSik = null
        };
        for (int i = 0; i < EnFazlaSik; i++)
        {
            form.Siklar.Add(i < siklar.Count ? siklar[i].Metin : "");
            if (i < siklar.Count && siklar[i].DogruMu) form.DogruSik = i;
        }
        return form;
    }

    // ---------------- EKLE ----------------
    public async Task<string?> EkleAsync(SoruFormu form, int ogretmenId)
    {
        var (hata, secenekler, kazanimIdler) = await DogrulaAsync(form);
        if (hata != null) return hata;

        var soru = new Soru
        {
            OgretmenId = ogretmenId,
            Metin = form.Metin!.Trim(),
            Tip = form.Tip!,
            Zorluk = form.Zorluk,
            AnahtarNoktalar = form.Tip == SoruTipleri.AcikUclu ? form.AnahtarNoktalar?.Trim() : null,
            Secenekler = secenekler,
            SoruKazanimlar = kazanimIdler.Select(id => new SoruKazanim { KazanimId = id }).ToList()
        };

        // Soru + şıklar + etiketler tek SaveChanges ile (tek işlem) kaydedilir
        _db.Sorular.Add(soru);
        await _db.SaveChangesAsync();
        return null;
    }

    // ---------------- GÜNCELLE ----------------
    public async Task<string?> GuncelleAsync(SoruFormu form, int ogretmenId)
    {
        var soru = await _db.Sorular
            .Include(s => s.SoruKazanimlar)
            .Include(s => s.Secenekler)
            .FirstOrDefaultAsync(s => s.Id == form.Id && s.OgretmenId == ogretmenId);
        if (soru == null) return "Soru bulunamadı.";

        // Sınavda kullanılan soru değişirse o sınav bozulur
        if (await _db.SinavSorular.AnyAsync(ss => ss.SoruId == soru.Id))
            return "Bu soru bir sınavda kullanılıyor, düzenlenemez. Gerekirse yeni bir soru ekleyin.";

        var (hata, secenekler, kazanimIdler) = await DogrulaAsync(form);
        if (hata != null) return hata;

        soru.Metin = form.Metin!.Trim();
        soru.Tip = form.Tip!;
        soru.Zorluk = form.Zorluk;
        soru.AnahtarNoktalar = form.Tip == SoruTipleri.AcikUclu ? form.AnahtarNoktalar?.Trim() : null;

        // 11. hafta: soru değiştiği için eski zorluk tahmini artık geçerli değil (yeniden analiz edilmeli)
        soru.TahminiZorluk = null;
        soru.AiZorlukTahmini = null;
        soru.ZorlukTahminKaynagi = null;
        soru.ZorlukTahminGerekcesi = null;
        soru.ZorlukTahminTarihi = null;

        // Şıklar: eskileri silinir, yenileri eklenir
        _db.Secenekler.RemoveRange(soru.Secenekler.ToList());
        foreach (var s in secenekler) soru.Secenekler.Add(s);

        // Etiketler: sadece farkı uygula (çıkarılanlar silinir, yeniler eklenir)
        var kaldirilacaklar = soru.SoruKazanimlar.Where(sk => !kazanimIdler.Contains(sk.KazanimId)).ToList();
        _db.SoruKazanimlar.RemoveRange(kaldirilacaklar);

        var mevcutlar = soru.SoruKazanimlar.Select(sk => sk.KazanimId).ToHashSet();
        foreach (var id in kazanimIdler.Where(id => !mevcutlar.Contains(id)))
            soru.SoruKazanimlar.Add(new SoruKazanim { KazanimId = id });

        await _db.SaveChangesAsync();
        return null;
    }

    // ---------------- SİL ----------------
    public async Task<string?> SilAsync(int id, int ogretmenId)
    {
        var soru = await _db.Sorular.FirstOrDefaultAsync(s => s.Id == id && s.OgretmenId == ogretmenId);
        if (soru == null) return "Soru bulunamadı.";

        if (await _db.SinavSorular.AnyAsync(ss => ss.SoruId == id))
            return "Bu soru bir sınavda kullanılıyor, silinemez. Önce sınavı silin.";

        // Şıklar ve kazanım etiketleri Cascade ile birlikte silinir
        _db.Sorular.Remove(soru);
        await _db.SaveChangesAsync();
        return null;
    }

    // ---------------- DOĞRULAMA KURALLARI (sunucu tarafı) ----------------
    private async Task<(string? Hata, List<Secenek> Secenekler, List<int> KazanimIdler)> DogrulaAsync(SoruFormu form)
    {
        var bos = (new List<Secenek>(), new List<int>());
        string metin = (form.Metin ?? "").Trim();

        if (metin.Length == 0)
            return ("Soru metni boş olamaz.", bos.Item1, bos.Item2);
        if (metin.Length > 2000)
            return ("Soru metni en fazla 2000 karakter olabilir.", bos.Item1, bos.Item2);
        if (form.Tip == null || !SoruTipleri.Tumu.Contains(form.Tip))
            return ("Geçersiz soru türü.", bos.Item1, bos.Item2);
        if (form.Zorluk < 1 || form.Zorluk > 3)
            return ("Zorluk 1 (kolay), 2 (orta) veya 3 (zor) olmalı.", bos.Item1, bos.Item2);

        // Kazanım: en az bir tane, hepsi gerçekten var olmalı
        var kazanimIdler = (form.KazanimIdler ?? new()).Distinct().ToList();
        if (kazanimIdler.Count == 0)
            return ("En az bir kazanım seçin.", bos.Item1, bos.Item2);
        int varOlan = await _db.Kazanimlar.CountAsync(k => kazanimIdler.Contains(k.Id));
        if (varOlan != kazanimIdler.Count)
            return ("Seçilen kazanımlardan biri bulunamadı.", bos.Item1, bos.Item2);

        var secenekler = new List<Secenek>();

        if (form.Tip == SoruTipleri.CoktanSecmeli)
        {
            var siklar = form.Siklar ?? new();
            if (form.DogruSik == null || form.DogruSik < 0 || form.DogruSik >= siklar.Count
                || string.IsNullOrWhiteSpace(siklar[form.DogruSik.Value]))
                return ("Doğru şıkkı işaretleyin (dolu bir şık olmalı).", bos.Item1, bos.Item2);

            for (int i = 0; i < siklar.Count && i < EnFazlaSik; i++)
            {
                string sik = (siklar[i] ?? "").Trim();
                if (sik.Length == 0) continue;   // Boş kutu atlanır
                if (sik.Length > 500)
                    return ("Bir şık en fazla 500 karakter olabilir.", bos.Item1, bos.Item2);
                secenekler.Add(new Secenek { Metin = sik, DogruMu = i == form.DogruSik });
            }

            if (secenekler.Count < 2)
                return ("Çoktan seçmeli soruda en az 2 şık olmalı.", bos.Item1, bos.Item2);
            if (secenekler.Select(s => s.Metin).Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != secenekler.Count)
                return ("Aynı şık iki kez yazılamaz.", bos.Item1, bos.Item2);
        }
        else // Açık uçlu
        {
            // AI ön değerlendirmesi (10. hafta) bu noktalara göre puan verecek
            if (string.IsNullOrWhiteSpace(form.AnahtarNoktalar))
                return ("Açık uçlu soruda beklenen cevabın anahtar noktalarını yazın.", bos.Item1, bos.Item2);
            if (form.AnahtarNoktalar.Trim().Length > 1000)
                return ("Anahtar noktalar en fazla 1000 karakter olabilir.", bos.Item1, bos.Item2);
        }

        return (null, secenekler, kazanimIdler);
    }
}
