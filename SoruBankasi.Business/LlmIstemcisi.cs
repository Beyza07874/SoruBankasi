using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// Bir LLM çağrısının kime / neye ait olduğu (AI kullanım günlüğüne yazılır)
public record LlmCagriBilgisi(string Islem, int? OgretmenId = null, int? CevapId = null, int? SoruId = null);

// YAPAY ZEKÂ İSTEMCİSİ (10. haftada yazıldı, 11. haftada ortak sınıfa ayrıldı)
//
// Uygulamadaki BÜTÜN LLM çağrıları buradan geçer:
//   - Açık uçlu cevap ön değerlendirme (10. hafta)
//   - Soru zorluk tahmini (11. hafta)
//   - Kazanım raporu özeti (12. hafta)
// Böylece API adresi, anahtar, zaman aşımı ve "AI kullanım günlüğü" tek yerde yönetilir.
//
// OpenAI uyumlu "chat/completions" API'si kullanılır (OpenAI, Google Gemini, Groq ... hepsi çalışır).
public class LlmIstemcisi
{
    private readonly HttpClient _http;
    private readonly AppDbContext _db;
    private readonly YapayZekaAyarlari _ayar;

    public LlmIstemcisi(HttpClient http, AppDbContext db, YapayZekaAyarlari ayar)
    {
        _http = http;
        _db = db;
        _ayar = ayar;
    }

    public bool AyarliMi => _ayar.AyarliMi;
    public string ModelAdi => _ayar.Model;

    // Modelin yazdığı metni döndürür. Hata / zaman aşımı olursa istisna fırlatır (çağıran taraf yedek yönteme geçer).
    // Her çağrı (başarılı ya da başarısız) AiKullanimKayitlari tablosuna yazılır.
    public async Task<string> SorAsync(string sistemIstemi, string kullaniciIstemi, LlmCagriBilgisi bilgi)
    {
        if (!AyarliMi)
            throw new InvalidOperationException("Yapay zekâ API anahtarı tanımlı değil.");

        string adres = _ayar.BaseUrl.TrimEnd('/') + "/chat/completions";

        var govde = new
        {
            model = _ayar.Model,
            temperature = 0,   // Aynı girdiye mümkün olduğunca aynı sonuç gelsin (tutarlılık)
            messages = new object[]
            {
                new { role = "system", content = sistemIstemi },
                new { role = "user", content = kullaniciIstemi }
            }
        };

        var kayit = new AiKullanimKaydi
        {
            Tarih = DateTime.Now,
            Islem = Kisalt(bilgi.Islem, 100),
            Model = Kisalt(_ayar.Model, 100),
            Istem = sistemIstemi + "\n\n" + kullaniciIstemi,
            CevapId = bilgi.CevapId,
            SoruId = bilgi.SoruId,
            OgretmenId = bilgi.OgretmenId
        };

        var sure = Stopwatch.StartNew();
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, adres);
            istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _ayar.ApiAnahtari);
            istek.Content = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");

            using var yanit = await _http.SendAsync(istek);
            string ham = await yanit.Content.ReadAsStringAsync();
            kayit.Yanit = ham;

            if (!yanit.IsSuccessStatusCode)
                throw new HttpRequestException($"API {(int)yanit.StatusCode} hata kodu döndürdü.");

            string icerik = IcerikCikar(ham);
            kayit.Basarili = true;
            return icerik;
        }
        catch (TaskCanceledException)
        {
            kayit.Basarili = false;
            kayit.HataMesaji = "Zaman aşımı: API belirtilen sürede cevap vermedi.";
            throw new TimeoutException(kayit.HataMesaji);
        }
        catch (Exception ex)
        {
            kayit.Basarili = false;
            kayit.HataMesaji = Kisalt(ex.Message, 1000);
            throw;
        }
        finally
        {
            kayit.SureMs = (int)sure.ElapsedMilliseconds;
            _db.AiKullanimKayitlari.Add(kayit);
            await _db.SaveChangesAsync();
        }
    }

    // OpenAI biçimindeki yanıttan modelin yazdığı metni çıkarır
    private static string IcerikCikar(string hamJson)
    {
        using var doc = JsonDocument.Parse(hamJson);
        return doc.RootElement
                   .GetProperty("choices")[0]
                   .GetProperty("message")
                   .GetProperty("content")
                   .GetString()
               ?? throw new FormatException("Yapay zekâ boş yanıt döndürdü.");
    }

    // Model JSON'u ```json ... ``` içine koymuş olabilir: ilk { ile son } arası alınır.
    // JSON yoksa FormatException fırlatılır → çağıran taraf yedek yönteme geçer (hatalı çıktı yönetimi).
    public static JsonDocument JsonCikar(string icerik)
    {
        int bas = icerik.IndexOf('{');
        int son = icerik.LastIndexOf('}');
        if (bas < 0 || son <= bas)
            throw new FormatException("Yapay zekâ yanıtı JSON biçiminde değil.");

        try
        {
            return JsonDocument.Parse(icerik.Substring(bas, son - bas + 1));
        }
        catch (JsonException ex)
        {
            throw new FormatException("Yapay zekâ yanıtındaki JSON bozuk: " + ex.Message);
        }
    }

    public static string Kisalt(string metin, int uzunluk) =>
        metin.Length <= uzunluk ? metin : metin.Substring(0, uzunluk);
}
