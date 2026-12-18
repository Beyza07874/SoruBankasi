using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// OTOMATİK SINAV OLUŞTURUCU (7. hafta) — sadece öğretmenler
[Authorize(Roles = Roller.Ogretmen)]
public class SinavController : Controller
{
    private readonly SinavService _servis;
    private readonly SinavPdfService _pdf;                 // 9. hafta
    private readonly SinavUygulamaService _uygulama;       // 9. hafta
    private readonly ILogger<SinavController> _logger;

    public SinavController(SinavService servis, SinavPdfService pdf, SinavUygulamaService uygulama, ILogger<SinavController> logger)
    {
        _servis = servis;
        _pdf = pdf;
        _uygulama = uygulama;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _servis.ListeleAsync(User.KullaniciId());
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        ViewBag.Havuz = await _servis.HavuzOzetiAsync(User.KullaniciId());
        return View(new SinavFormu());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(SinavFormu form)
    {
        var (sinavId, hata) = await _servis.OlusturAsync(form, User.KullaniciId());
        if (hata != null)
        {
            ModelState.AddModelError("", hata);
            ViewBag.Havuz = await _servis.HavuzOzetiAsync(User.KullaniciId());
            return View(form);
        }

        TempData["Mesaj"] = "Sınav oluşturuldu.";
        return RedirectToAction(nameof(Detay), new { id = sinavId });
    }

    // Sınav kâğıdı (yazdırılabilir)
    public async Task<IActionResult> Detay(int id)
    {
        var sinav = await _servis.DetayAsync(id, User.KullaniciId());
        if (sinav == null) return NotFound();
        return View(sinav);
    }

    // ---------------- 9. HAFTA: PDF DIŞA AKTARMA ----------------
    // GET /Sinav/Pdf/5               → öğrenciye dağıtılacak sınav kâğıdı
    // GET /Sinav/Pdf/5?anahtar=true  → son sayfada cevap anahtarı
    public async Task<IActionResult> Pdf(int id, bool anahtar = false)
    {
        var sinav = await _servis.DetayAsync(id, User.KullaniciId());
        if (sinav == null) return NotFound();

        try
        {
            byte[] pdf = _pdf.Olustur(sinav, anahtar);
            string dosyaAdi = DosyaAdi.Temizle(sinav.Baslik) + (anahtar ? "_cevap_anahtari" : "") + ".pdf";
            return File(pdf, "application/pdf", dosyaAdi);
        }
        catch (Exception ex)
        {
            // PDF kütüphanesi hata verirse uygulama çökmez: hata loglanır, kullanıcıya mesaj gösterilir
            _logger.LogError(ex, "PDF oluşturulamadı. SinavId={SinavId}", id);
            TempData["Mesaj"] = "PDF oluşturulamadı: " + ex.Message;
            return RedirectToAction(nameof(Detay), new { id });
        }
    }


    // ---------------- 9. HAFTA: SINAVIN SONUÇLARI (öğretmen) ----------------
    public async Task<IActionResult> Sonuclar(int id)
    {
        var (sinav, sonuclar) = await _uygulama.SinavSonuclariAsync(id, User.KullaniciId());
        if (sinav == null) return NotFound();

        ViewBag.Sinav = sinav;
        return View(sonuclar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hata = await _servis.SilAsync(id, User.KullaniciId());
        TempData["Mesaj"] = hata ?? "Sınav silindi.";
        return RedirectToAction(nameof(Index));
    }
}
