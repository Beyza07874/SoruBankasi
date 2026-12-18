using System.Security.Claims;
using Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoruBankasi.Business;

namespace SoruBankasi.Web.Controllers;

// Kayıt, giriş, çıkış (5. hafta)
// Oturum: Giriş başarılı olunca kullanıcının bilgileri (Id, ad, rol) şifreli bir COOKIE'ye yazılır.
// Tarayıcı her istekte bu cookie'yi gönderir; sunucu kimin geldiğini buradan anlar.
public class HesapController : Controller
{
    private readonly HesapService _servis;

    public HesapController(HesapService servis)
    {
        _servis = servis;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl)
    {
        return View(new GirisModel { DonusAdresi = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var (kullanici, hata) = await _servis.GirisAsync(model.Email, model.Parola);
        if (kullanici == null)
        {
            ModelState.AddModelError("", hata!);
            return View(model);
        }

        // Kimlik bilgileri (claim'ler): kim olduğu ve rolü
        var claimler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id.ToString()),
            new(ClaimTypes.Name, kullanici.AdSoyad),
            new(ClaimTypes.Email, kullanici.Email),
            new(ClaimTypes.Role, kullanici.Rol)
        };
        var kimlik = new ClaimsIdentity(claimler, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik));

        // Açık yönlendirme (open redirect) saldırısına karşı sadece site içi adreslere dön
        if (!string.IsNullOrEmpty(model.DonusAdresi) && Url.IsLocalUrl(model.DonusAdresi))
            return Redirect(model.DonusAdresi);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View(new KayitModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // Asıl doğrulama iş katmanında (sunucu tarafı)
        var hata = await _servis.KayitAsync(model.AdSoyad, model.Email, model.Parola, model.ParolaTekrar);
        if (hata != null)
        {
            ModelState.AddModelError("", hata);
            return View(model);
        }

        TempData["Mesaj"] = "Kayıt başarılı. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Giris));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // Giriş yapmış ama yetkisi olmayan kullanıcı (ör. öğrenci soru bankasına girmeye çalışırsa)
    [HttpGet]
    public IActionResult YetkisizErisim()
    {
        Response.StatusCode = 403;
        return View();
    }
}
