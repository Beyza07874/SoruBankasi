using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SoruBankasi.Business;
using SoruBankasi.Data;
using SoruBankasi.Entities;

var builder = WebApplication.CreateBuilder(args);

// PDF kütüphanesi (9. hafta): ücretsiz Community lisansı kullanılıyor
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

builder.Services.AddControllersWithViews();

// Veritabanı bağlantısı (appsettings.json'daki DefaultConnection)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// OTURUM (5. hafta): Cookie tabanlı kimlik doğrulama
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Hesap/Giris";                  // Giriş yapmamış kullanıcı buraya gider
        options.AccessDeniedPath = "/Hesap/YetkisizErisim";  // Rolü yetmeyen kullanıcı buraya gider
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);   // 30 dk işlem yapılmazsa oturum düşer
        options.SlidingExpiration = true;                    // Her işlemde süre yenilenir
        options.Cookie.HttpOnly = true;                      // JavaScript cookie'yi okuyamaz (XSS'e karşı)
        options.Cookie.Name = "SoruBankasi.Oturum";
    });
builder.Services.AddAuthorization();

// İş katmanı servisleri
builder.Services.AddScoped<KazanimService>();
builder.Services.AddScoped<HesapService>();
builder.Services.AddScoped<SoruService>();
builder.Services.AddScoped<SinavService>();

// 9. hafta: sınav uygulama + PDF
builder.Services.AddScoped<SinavUygulamaService>();
builder.Services.AddScoped<SinavPdfService>();

// 10. hafta: AI ön değerlendirme + öğretmen onayı
// Ayarlar appsettings.json "YapayZeka" bölümünden; API anahtarı User Secrets'tan (geliştirme) veya
// ortam değişkeninden (sunucu: YapayZeka__ApiAnahtari) okunur → Git deposuna asla girmez.
var yapayZekaAyarlari = builder.Configuration.GetSection("YapayZeka").Get<YapayZekaAyarlari>() ?? new YapayZekaAyarlari();
builder.Services.AddSingleton(yapayZekaAyarlari);

// Bütün LLM çağrıları tek istemciden geçer (11. haftada ortak sınıfa ayrıldı)
builder.Services.AddHttpClient<LlmIstemcisi>(c =>
    c.Timeout = TimeSpan.FromSeconds(yapayZekaAyarlari.ZamanAsimiSaniye));   // API cevap vermezse sonsuza kadar beklenmez
builder.Services.AddScoped<AcikUcluDegerlendirmeService>();
builder.Services.AddScoped<DegerlendirmeService>();

// 11. hafta: soru zorluk tahmini (madde analizi + AI)
builder.Services.AddScoped<ZorlukTahminService>();

// 12. hafta: kazanım analizi, raporlar, PDF/CSV dışa aktarma
builder.Services.AddScoped<KazanimAnaliziService>();
builder.Services.AddScoped<RaporPdfService>();

var app = builder.Build();

// Açılışta bekleyen migration'ları uygula ve örnek veriyi ekle (veritabanı boşsa)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
    }
    catch (InvalidOperationException ex) when (ex.Message.Contains("pending changes", StringComparison.OrdinalIgnoreCase))
    {
        // Veri modeli değişmiş ama migration eklenmemiş: anlaşılır bir mesajla dur (14. hafta: kurulum kolaylığı)
        throw new InvalidOperationException(
            "Veri modelinde migration'ı eklenmemiş değişiklik var. Paket Yöneticisi Konsolu'nda şunu çalıştırın:\n" +
            "Add-Migration Hafta9_12 -Project SoruBankasi.Data -StartupProject \"Kazanım Bazlı Soru Bankası ve Otomotik Sınav\"\n" +
            "Ayrıntı: docs/kurulum.md", ex);
    }
    DbSeeder.Seed(db);

    // Demo için sentetik sınav sonuçları (sadece appsettings.Development.json'da açık)
    if (builder.Configuration.GetValue<bool>("OrnekSonuclariEkle"))
        DbSeeder.OrnekSonuclariEkle(db);
    // appsettings.json'daki "OgretmenEpostalari" listesindeki hesaplar öğretmen yapılır
    var ogretmenEpostalari = builder.Configuration.GetSection("OgretmenEpostalari").Get<string[]>() ?? Array.Empty<string>();
    foreach (var eposta in ogretmenEpostalari)
    {
        string arananEposta = eposta.Trim().ToLowerInvariant();
        var kullanici = db.Kullanicilar.FirstOrDefault(k => k.Email == arananEposta);
        if (kullanici != null && kullanici.Rol != Roller.Ogretmen)
        {
            kullanici.Rol = Roller.Ogretmen;
            kullanici.BasarisizGirisSayisi = 0;
            kullanici.KilitBitis = null;
        }
    }
    db.SaveChanges();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 / 400 gibi durumlarda boş sayfa yerine anlaşılır mesaj
app.UseStatusCodePagesWithReExecute("/Home/Durum/{0}");

app.UseHttpsRedirection();
app.UseRouting();

// Sıra önemli: önce "kimsin?" (Authentication), sonra "yetkin var mı?" (Authorization)
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
