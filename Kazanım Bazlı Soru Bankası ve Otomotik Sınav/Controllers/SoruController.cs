using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// SORU BANKASI (6. hafta) — sadece öğretmenler erişebilir
[Authorize(Roles = Roller.Ogretmen)]
public class SoruController : Controller
{
    private readonly SoruService _servis;
    private readonly KazanimService _kazanimServis;

    public SoruController(SoruService servis, KazanimService kazanimServis)
    {
        _servis = servis;
        _kazanimServis = kazanimServis;
    }

    // LİSTELE + FİLTRELE: /Soru?KazanimId=2&Tip=CoktanSecmeli&Zorluk=1&Arama=küme
    public async Task<IActionResult> Index(SoruFiltre filtre)
    {
        ViewBag.Filtre = filtre;
        ViewBag.Kazanimlar = await _kazanimServis.ListeleAsync(null);
        ViewBag.Dersler = await _kazanimServis.DersleriGetirAsync();

        var liste = await _servis.ListeleAsync(User.KullaniciId(), filtre);
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await FormVerisiniHazirla();
        return View("Form", new SoruFormu());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(SoruFormu form)
    {
        var hata = await _servis.EkleAsync(form, User.KullaniciId());
        if (hata != null)
        {
            ModelState.AddModelError("", hata);
            await FormVerisiniHazirla();
            return View("Form", form);
        }

        TempData["Mesaj"] = "Soru eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var form = await _servis.FormuGetirAsync(id, User.KullaniciId());
        if (form == null) return NotFound();   // Başkasının sorusu da "bulunamadı" görünür

        await FormVerisiniHazirla();
        return View("Form", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(SoruFormu form)
    {
        var hata = await _servis.GuncelleAsync(form, User.KullaniciId());
        if (hata != null)
        {
            ModelState.AddModelError("", hata);
            await FormVerisiniHazirla();
            return View("Form", form);
        }

        TempData["Mesaj"] = "Soru güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hata = await _servis.SilAsync(id, User.KullaniciId());
        TempData["Mesaj"] = hata ?? "Soru silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki kazanım listesi (derse göre gruplu gösterilir)
    private async Task FormVerisiniHazirla()
    {
        ViewBag.Kazanimlar = await _kazanimServis.ListeleAsync(null);
    }
}
