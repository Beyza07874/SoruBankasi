using System.Security.Claims;

namespace Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;

// Giriş yapan kullanıcının Id'sini cookie'deki claim'den okur.
// Kullanım (Controller içinde): int ogretmenId = User.KullaniciId();
public static class KullaniciBilgisi
{
    public static int KullaniciId(this ClaimsPrincipal kullanici)
    {
        var deger = kullanici.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(deger, out int id) ? id : 0;
    }
}
