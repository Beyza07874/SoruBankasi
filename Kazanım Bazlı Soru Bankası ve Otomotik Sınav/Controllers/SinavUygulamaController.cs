using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// SINAV UYGULAMA (9. hafta): öğrenci sınava girer, cevaplar, teslim eder, sonucunu görür.
// Akış: Index (Sınavlarım) → Baslat → Coz (sınav kâğıdı) → Teslim → Sonuc
[Authorize]
public class SinavUygulamaController : Controller
{
    private readonly SinavUygulamaService _servis;
    private readonly DegerlendirmeService _degerlendirme;

    public SinavUygulamaController(SinavUygulamaService servis, DegerlendirmeService degerlendirme)
    {
        _servis = servis;
        _degerlendirme = degerlendirme;
    }

    // GET /SinavUygulama → öğrencinin sınav listesi
    [Authorize(Roles = Roller.Ogrenci)]
    public async Task<IActionResult> Index()
    {
        var liste = await _servis.OgrenciSinavlariAsync(User.KullaniciId());
        return View(liste);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Ogrenci)]
    public async Task<IActionResult> Baslat(int id)
    {
        var (sonucId, hata) = await _servis.BaslatAsync(id, User.KullaniciId());
        if (hata != null)
        {
            TempData["Mesaj"] = hata;
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Coz), new { id = sonucId });
    }

    // GET /SinavUygulama/Coz/7  (7 = Sonuc Id)
    [Authorize(Roles = Roller.Ogrenci)]
    public async Task<IActionResult> Coz(int id)
    {
        var sonuc = await _servis.CozumAsync(id, User.KullaniciId());
        if (sonuc == null) return NotFound();

        // Teslim edilmiş sınav tekrar çözülemez
        if (sonuc.TeslimTarihi != null)
            return RedirectToAction(nameof(Sonuc), new { id });

        return View(sonuc);
    }

    // POST /SinavUygulama/Teslim/7
    // Form alanları: secim[SoruId] = SecenekId   |   acik[SoruId] = yazılan metin
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Ogrenci)]
    public async Task<IActionResult> Teslim(int id, Dictionary<int, int>? secim, Dictionary<int, string>? acik)
    {
        var (hata, gecTeslim) = await _servis.TeslimEtAsync(
            id, User.KullaniciId(), secim ?? new(), acik ?? new());

        if (hata != null)
        {
            TempData["Mesaj"] = hata;
            return RedirectToAction(nameof(Sonuc), new { id });
        }

        // 10. hafta: Açık uçlu cevaplar için AI ön değerlendirme.
        // Cevaplar YUKARIDA zaten kaydedildi; AI hata verse bile cevap kaybolmaz.
        await _degerlendirme.SonucIcinOnDegerlendirmeAsync(id);

        TempData["Mesaj"] = gecTeslim
            ? "Sınav teslim edildi (süre dolduktan sonra teslim edildi, öğretmeninize bildirilecek)."
            : "Sınav teslim edildi.";
        return RedirectToAction(nameof(Sonuc), new { id });
    }

    // GET /SinavUygulama/Sonuc/7
    // Öğrenci sadece kendi sonucunu, öğretmen sadece kendi sınavlarının sonuçlarını görebilir (kontrol iş katmanında).
    public async Task<IActionResult> Sonuc(int id)
    {
        bool ogretmenMi = User.IsInRole(Roller.Ogretmen);
        var sonuc = await _servis.SonucGetirAsync(id, User.KullaniciId(), ogretmenMi);
        if (sonuc == null) return NotFound();

        if (sonuc.TeslimTarihi == null && !ogretmenMi)
            return RedirectToAction(nameof(Coz), new { id });

        ViewBag.OgretmenMi = ogretmenMi;
        return View(sonuc);
    }
}
