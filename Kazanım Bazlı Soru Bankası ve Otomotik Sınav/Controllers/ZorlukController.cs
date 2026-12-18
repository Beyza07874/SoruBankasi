using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Web.Controllers;

// AI SORU ZORLUK TAHMİNİ (11. hafta) — sadece öğretmenler
// Akış: Index (tablo) → "Analizi çalıştır" → tahminleri incele → "Bankaya uygula"
[Authorize(Roles = Roller.Ogretmen)]
public class ZorlukController : Controller
{
    private readonly ZorlukTahminService _servis;

    public ZorlukController(ZorlukTahminService servis)
    {
        _servis = servis;
    }

    public async Task<IActionResult> Index()
    {
        var sorular = await _servis.ListeleAsync(User.KullaniciId());
        ViewBag.LlmAyarli = _servis.LlmAyarliMi;
        ViewBag.Dogrulama = ZorlukTahminService.Dogrula(sorular);
        return View(sorular);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analiz()
    {
        var ozet = await _servis.AnalizEtAsync(User.KullaniciId());
        TempData["Mesaj"] = $"{ozet.SoruSayisi} soru analiz edildi: {ozet.GecmisVeri} tanesi geçmiş veriden, " +
                            $"{ozet.Llm} tanesi yapay zekâ ile, {ozet.Kural} tanesi kural ile tahmin edildi.";
        if (ozet.Uyarilar.Count > 0)
            TempData["Uyarilar"] = string.Join("\n", ozet.Uyarilar);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AiTahmin(int id)
    {
        var hata = await _servis.AiIleTahminEtAsync(id, User.KullaniciId());
        TempData[hata == null ? "Mesaj" : "Hata"] = hata ?? $"Soru #{id} yapay zekâ ile yeniden tahmin edildi.";
        return RedirectToAction(nameof(Index));
    }

    // Tahmini zorluğu sorunun asıl zorluğu yap (bundan sonraki sınavlar yeni zorlukla oluşturulur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uygula(int id)
    {
        var hata = await _servis.UygulaAsync(id, User.KullaniciId());
        TempData[hata == null ? "Mesaj" : "Hata"] = hata ?? $"Soru #{id} zorluğu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeriyeDayalilariUygula()
    {
        int sayi = await _servis.VeriyeDayalilariUygulaAsync(User.KullaniciId());
        TempData["Mesaj"] = sayi == 0
            ? "Güncellenecek soru yok: veriye dayalı tahminler zaten mevcut zorlukla aynı."
            : $"{sayi} sorunun zorluğu geçmiş veriye göre güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
