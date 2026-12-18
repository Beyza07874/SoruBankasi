using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Kazanımlarla ilgili iş kuralları burada
public class KazanimService
{
    private readonly AppDbContext _db;

    public KazanimService(AppDbContext db)
    {
        _db = db;
    }

    // Listele + ara (filtreleme)
    public Task<List<Kazanim>> ListeleAsync(string? arama)
    {
        var sorgu = _db.Kazanimlar.AsQueryable();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sorgu = sorgu.Where(k => k.Kod.Contains(arama)
                                  || k.Aciklama.Contains(arama)
                                  || k.Ders.Contains(arama));
        }

        return sorgu.OrderBy(k => k.Ders).ThenBy(k => k.Kod).ToListAsync();
    }

    // Filtre kutuları için ders adları (tekrarsız)
    public Task<List<string>> DersleriGetirAsync()
    {
        return _db.Kazanimlar.Select(k => k.Ders).Distinct().OrderBy(d => d).ToListAsync();
    }

    // Her kazanımda kaç soru var? (kazanım listesinde gösterilir)
    public Task<Dictionary<int, int>> SoruSayilariAsync()
    {
        return _db.SoruKazanimlar
            .GroupBy(sk => sk.KazanimId)
            .Select(g => new { g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Sayi);
    }

    public async Task<Kazanim?> GetirAsync(int id)
    {
        return await _db.Kazanimlar.FindAsync(id);
    }

    // Ekle: aynı kod iki kez eklenemez
    public async Task<string?> EkleAsync(Kazanim kazanim)
    {
        string? hata = Dogrula(kazanim);
        if (hata != null) return hata;

        if (await _db.Kazanimlar.AnyAsync(k => k.Kod == kazanim.Kod))
            return "Bu kazanım kodu zaten var.";

        // HATA DÜZELTMESİ (13. hafta) – "overposting": Formdan gelen nesne doğrudan kaydedilmez.
        // Aksi halde forma elle "SoruKazanimlar[0].SoruId=..." eklenerek başka sorulara etiket bağlanabilirdi.
        // Sadece formda olması gereken 3 alan yeni bir nesneye kopyalanır.
        var yeni = new Kazanim { Kod = kazanim.Kod, Ders = kazanim.Ders, Aciklama = kazanim.Aciklama };
        _db.Kazanimlar.Add(yeni);
        await _db.SaveChangesAsync();
        kazanim.Id = yeni.Id;
        return null; // null = hata yok
    }

    // Güncelle: başka bir kazanımın kodunu alamaz
    public async Task<string?> GuncelleAsync(Kazanim kazanim)
    {
        string? hata = Dogrula(kazanim);
        if (hata != null) return hata;

        if (await _db.Kazanimlar.AnyAsync(k => k.Kod == kazanim.Kod && k.Id != kazanim.Id))
            return "Bu kazanım kodu başka bir kayıtta kullanılıyor.";

        // HATA DÜZELTMESİ (13. hafta) – "overposting": Update(kazanim) formdan gelen BÜTÜN alanları
        // (ilişkili kayıtlar dahil) yazıyordu. Artık kayıt veritabanından okunup sadece 3 alan güncelleniyor.
        var mevcut = await _db.Kazanimlar.FindAsync(kazanim.Id);
        if (mevcut == null)
            return "Kazanım bulunamadı.";

        mevcut.Kod = kazanim.Kod;
        mevcut.Ders = kazanim.Ders;
        mevcut.Aciklama = kazanim.Aciklama;
        await _db.SaveChangesAsync();
        return null;
    }

    // Sil: bağlı soru varsa silinmez
    public async Task<string?> SilAsync(int id)
    {
        var kazanim = await _db.Kazanimlar.FindAsync(id);
        if (kazanim == null)
            return "Kazanım bulunamadı.";

        if (await _db.SoruKazanimlar.AnyAsync(sk => sk.KazanimId == id))
            return "Bu kazanıma bağlı sorular var, önce soruların etiketini kaldırın.";

        _db.Kazanimlar.Remove(kazanim);
        await _db.SaveChangesAsync();
        return null;
    }

    // Sunucu tarafı doğrulama (boşlukları temizler, uzunlukları kontrol eder)
    private static string? Dogrula(Kazanim kazanim)
    {
        kazanim.Kod = (kazanim.Kod ?? "").Trim().ToUpperInvariant();
        kazanim.Ders = (kazanim.Ders ?? "").Trim();
        kazanim.Aciklama = (kazanim.Aciklama ?? "").Trim();

        if (kazanim.Kod.Length == 0 || kazanim.Kod.Length > 30)
            return "Kazanım kodu 1-30 karakter olmalı.";
        if (kazanim.Ders.Length == 0 || kazanim.Ders.Length > 100)
            return "Ders adı 1-100 karakter olmalı.";
        if (kazanim.Aciklama.Length == 0 || kazanim.Aciklama.Length > 500)
            return "Açıklama 1-500 karakter olmalı.";
        return null;
    }
}
