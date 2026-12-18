using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// SONUÇ VE KAZANIM ANALİZİ (12. hafta)
// Öğretmen: bütün sınavların özeti, sınav raporu, CSV / PDF dışa aktarma, AI özet
// Öğrenci:  kendi sonucunun kazanım raporu (sınıf ortalamasıyla karşılaştırmalı)
[Authorize]
public class RaporController : Controller
{
    private readonly KazanimAnaliziService _servis;
    private readonly RaporPdfService _pdf;
    private readonly ILogger<RaporController> _logger;

    public RaporController(KazanimAnaliziService servis, RaporPdfService pdf, ILogger<RaporController> logger)
    {
        _servis = servis;
        _pdf = pdf;
        _logger = logger;
    }

    // GET /Rapor → öğretmenin bütün sınavları + bütün sınavlardaki kazanım başarısı
    [Authorize(Roles = Roller.Ogretmen)]
    public async Task<IActionResult> Index()
    {
        var rapor = await _servis.GenelRaporAsync(User.KullaniciId());
        ViewBag.Ozet = KazanimHesaplayici.KuralOzeti(rapor.Rapor);
        return View(rapor);
    }

    // GET /Rapor/Sinav/5
    [Authorize(Roles = Roller.Ogretmen)]
    public async Task<IActionResult> Sinav(int id)
    {
        var rapor = await _servis.SinavRaporuAsync(id, User.KullaniciId());
        if (rapor == null) return NotFound();

        // "AI özet üret" düğmesine basıldıysa o özet gösterilir, yoksa kural tabanlı özet
        var (ozet, yapayZeka) = KayitliOzet(id) ?? (KazanimHesaplayici.KuralOzeti(rapor.Rapor), false);
        ViewBag.Ozet = ozet;
        ViewBag.OzetYapayZeka = yapayZeka;
        ViewBag.LlmAyarli = _servis.LlmAyarliMi;
        return View(rapor);
    }

    // POST /Rapor/AiOzet/5 → yapay zekâdan özet ve iyileştirme önerisi iste (sayfa her açıldığında değil, istenince)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Ogretmen)]
    public async Task<IActionResult> AiOzet(int id)
    {
        var rapor = await _servis.SinavRaporuAsync(id, User.KullaniciId());
        if (rapor == null) return NotFound();

        var (metin, yapayZeka) = await _servis.OzetUretAsync(rapor.Rapor, rapor.Sinav.Baslik, User.KullaniciId());
        TempData["AiOzetSinav"] = id;
        TempData["AiOzet"] = metin;
        TempData["AiOzetKaynak"] = yapayZeka ? "LLM" : "Kural";
        if (!yapayZeka)
            TempData["Hata"] = "Yapay zekâ özeti alınamadı (API anahtarı yok veya servis hata verdi). Kural tabanlı özet gösteriliyor.";
        return RedirectToAction(nameof(Sinav), new { id });
    }

    // GET /Rapor/Csv/5 → Excel'de açılabilen CSV
    [Authorize(Roles = Roller.Ogretmen)]
    public async Task<IActionResult> Csv(int id)
    {
        var rapor = await _servis.SinavRaporuAsync(id, User.KullaniciId());
        if (rapor == null) return NotFound();

        byte[] dosya = KazanimAnaliziService.CsvOlustur(rapor);
        return File(dosya, "text/csv; charset=utf-8", DosyaAdi.Temizle(rapor.Sinav.Baslik) + "_kazanim_raporu.csv");
    }

    // GET /Rapor/Pdf/5
    [Authorize(Roles = Roller.Ogretmen)]
    public async Task<IActionResult> Pdf(int id)
    {
        var rapor = await _servis.SinavRaporuAsync(id, User.KullaniciId());
        if (rapor == null) return NotFound();

        string ozet = KayitliOzet(id)?.Metin ?? KazanimHesaplayici.KuralOzeti(rapor.Rapor);
        try
        {
            byte[] pdf = _pdf.Olustur(rapor, ozet);
            return File(pdf, "application/pdf", DosyaAdi.Temizle(rapor.Sinav.Baslik) + "_kazanim_raporu.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rapor PDF'i oluşturulamadı. SinavId={SinavId}", id);
            TempData["Hata"] = "PDF oluşturulamadı: " + ex.Message;
            return RedirectToAction(nameof(Sinav), new { id });
        }
    }

    // GET /Rapor/Ogrenci/7  (7 = Sonuc Id) → öğrenci kendi raporunu, öğretmen kendi sınavındaki öğrencinin raporunu görür
    public async Task<IActionResult> Ogrenci(int id)
    {
        bool ogretmenMi = User.IsInRole(Roller.Ogretmen);
        var rapor = await _servis.OgrenciRaporuAsync(id, User.KullaniciId(), ogretmenMi);
        if (rapor == null) return NotFound();

        ViewBag.OgretmenMi = ogretmenMi;
        return View(rapor);
    }

    // TempData'daki AI özeti bu sınava aitse döndürür (Peek: sayfa yenilense / PDF indirilse de kaybolmaz)
    private (string Metin, bool YapayZeka)? KayitliOzet(int sinavId)
    {
        if (TempData.Peek("AiOzetSinav") is int kayitliId && kayitliId == sinavId
            && TempData.Peek("AiOzet") is string metin)
        {
            return (metin, TempData.Peek("AiOzetKaynak") as string == "LLM");
        }
        return null;
    }
}
