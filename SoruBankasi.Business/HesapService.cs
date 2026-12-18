using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// KİMLİK DOĞRULAMA (5. hafta): kayıt ve giriş kuralları
// Oturum (cookie) Web katmanında açılır; bu sınıf sadece "bu kişi kim, girebilir mi?" sorusunu cevaplar.
public class HesapService
{
    // 5 hatalı denemeden sonra hesap 5 dakika kilitlenir
    public const int MaksimumHataliDeneme = 5;
    public static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public HesapService(AppDbContext db)
    {
        _db = db;
    }

    // ---------------- KAYIT ----------------
    // Başarılıysa null, hata varsa hata mesajı döndürür.
    public async Task<string?> KayitAsync(string adSoyad, string email, string parola, string parolaTekrar)
    {
        adSoyad = (adSoyad ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();
        parola ??= "";

        if (adSoyad.Length < 3 || adSoyad.Length > 100)
            return "Ad soyad 3-100 karakter arasında olmalı.";
        if (email.Length > 200 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            return "Geçerli bir e-posta adresi girin.";
        if (parola.Length < 8)
            return "Parola en az 8 karakter olmalı.";
        if (!parola.Any(char.IsLetter) || !parola.Any(char.IsDigit))
            return "Parola en az bir harf ve bir rakam içermeli.";
        if (parola != parolaTekrar)
            return "Parolalar aynı değil.";
        if (await _db.Kullanicilar.AnyAsync(k => k.Email == email))
            return "Bu e-posta ile zaten kayıt olunmuş.";

        _db.Kullanicilar.Add(new Kullanici
        {
            AdSoyad = adSoyad,
            Email = email,
            ParolaHash = BCrypt.Net.BCrypt.HashPassword(parola),   // Parola ASLA düz metin saklanmaz
            Rol = Roller.Ogrenci                                     // Kendi kendine kayıt olan herkes öğrencidir
        });
        await _db.SaveChangesAsync();
        return null;
    }

    // ---------------- GİRİŞ ----------------
    // Başarılıysa (kullanıcı, null), hatalıysa (null, hata mesajı) döner.
    public async Task<(Kullanici? Kullanici, string? Hata)> GirisAsync(string email, string parola)
    {
        email = (email ?? "").Trim().ToLowerInvariant();
        parola ??= "";

        var kullanici = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.Email == email);

        // Güvenlik: "e-posta yok" ile "parola yanlış" AYNI mesajı verir.
        // Böylece saldırgan hangi e-postaların kayıtlı olduğunu öğrenemez.
        const string genelHata = "E-posta veya parola hatalı.";
        if (kullanici == null)
            return (null, genelHata);

        // Hesap kilitli mi?
        if (kullanici.KilitBitis != null && kullanici.KilitBitis > DateTime.Now)
        {
            int kalanDakika = (int)Math.Ceiling((kullanici.KilitBitis.Value - DateTime.Now).TotalMinutes);
            return (null, $"Çok fazla hatalı deneme. Hesap {kalanDakika} dakika kilitli.");
        }

        if (!BCrypt.Net.BCrypt.Verify(parola, kullanici.ParolaHash))
        {
            kullanici.BasarisizGirisSayisi++;
            if (kullanici.BasarisizGirisSayisi >= MaksimumHataliDeneme)
            {
                kullanici.KilitBitis = DateTime.Now + KilitSuresi;
                kullanici.BasarisizGirisSayisi = 0;
                await _db.SaveChangesAsync();
                return (null, $"Çok fazla hatalı deneme. Hesap {KilitSuresi.TotalMinutes} dakika kilitlendi.");
            }
            await _db.SaveChangesAsync();
            return (null, genelHata);
        }

        // Başarılı giriş: sayaç ve kilit sıfırlanır
        kullanici.BasarisizGirisSayisi = 0;
        kullanici.KilitBitis = null;
        await _db.SaveChangesAsync();
        return (kullanici, null);
    }
}
