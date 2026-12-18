using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// AÇIK UÇLU CEVAP DEĞERLENDİRME + ÖĞRETMEN ONAYI (10. hafta) — sadece öğretmenler
// Yapay zekâ puanı yalnızca ÖNERİDİR; nihai puanı öğretmen bu ekranda verir.
[Authorize(Roles = Roller.Ogretmen)]
public class DegerlendirmeController : Controller
{
    private readonly DegerlendirmeService _servis;
    private readonly YapayZekaAyarlari _ayar;

    public DegerlendirmeController(DegerlendirmeService servis, YapayZekaAyarlari ayar)
    {
        _servis = servis;
        _ayar = ayar;
    }

    // GET /Degerlendirme            → onay bekleyenler
    // GET /Degerlendirme?tumu=true  → onaylananlar dahil hepsi
    public async Task<IActionResult> Index(bool tumu = false)
    {
        var liste = await _servis.ListeleAsync(User.KullaniciId(), tumu);
        ViewBag.Tumu = tumu;
        ViewBag.LlmAyarli = _ayar.AyarliMi;
        return View(liste);
    }

    public async Task<IActionResult> Incele(int id)
    {
        var inceleme = await _servis.IncelemeAsync(id, User.KullaniciId());
        if (inceleme == null) return NotFound();
        return View(inceleme);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, int puan, string? ogretmenNotu)   // int: "7.5" gibi ondalık yazımlar kültüre göre (7,5 / 75) yanlış okunmasın
    {
        var hata = await _servis.OnaylaAsync(id, User.KullaniciId(), puan, ogretmenNotu);
        if (hata != null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Incele), new { id });
        }

        TempData["Mesaj"] = "Puan onaylandı ve kesinleşti.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> YenidenDegerlendir(int id)
    {
        var hata = await _servis.YenidenDegerlendirAsync(id, User.KullaniciId());
        TempData[hata == null ? "Mesaj" : "Hata"] = hata ?? "Cevap yeniden değerlendirildi.";
        return RedirectToAction(nameof(Incele), new { id });
    }

    // ---------------- 11. HAFTA: YARI OTOMATİK (TOPLU) DEĞERLENDİRME ----------------
    // GET /Degerlendirme/Toplu            → bütün bekleyenler, soru soru gruplu
    // GET /Degerlendirme/Toplu?sinavId=3  → sadece bir sınav
    public async Task<IActionResult> Toplu(int? sinavId)
    {
        ViewBag.SinavId = sinavId;
        ViewBag.Sinavlar = await _servis.BekleyenSinavlarAsync(User.KullaniciId());
        return View(await _servis.TopluListeAsync(User.KullaniciId(), sinavId));
    }

    // Form alanları: secilen = işaretli CevapId'ler  |  puan[CevapId] = kutudaki puan
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TopluOnayla(int? sinavId, List<int>? secilen, Dictionary<int, int>? puan)
    {
        var (onaylanan, hatalar) = await _servis.TopluOnaylaAsync(User.KullaniciId(), puan ?? new(), secilen ?? new());

        if (onaylanan > 0)
            TempData["Mesaj"] = $"{onaylanan} cevap onaylandı ve puanları kesinleşti.";
        if (hatalar.Count > 0)
            TempData["Hata"] = string.Join("\n", hatalar);

        return RedirectToAction(nameof(Toplu), new { sinavId });
    }

    // GET /Degerlendirme/Gunluk → AI kullanım günlüğü (sadece bu öğretmenin işlemleri)
    public async Task<IActionResult> Gunluk()
    {
        ViewBag.ModelAdi = _ayar.Model;
        ViewBag.LlmAyarli = _ayar.AyarliMi;
        return View(await _servis.GunlukAsync(User.KullaniciId()));
    }
}
