namespace SoruBankasi.Business;

// appsettings.json → "YapayZeka" bölümü (10. hafta)
// API anahtarı GİZLİ bilgidir: appsettings.json'a değil, User Secrets'a yazılır (Git'e gitmesin).
// OpenAI uyumlu her servis çalışır (OpenAI, Google Gemini, Groq ...): sadece BaseUrl ve Model değişir.
public class YapayZekaAyarlari
{
    public string? ApiAnahtari { get; set; }
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";
    public string Model { get; set; } = "gemini-2.5-flash";
    public int ZamanAsimiSaniye { get; set; } = 30;

    public bool AyarliMi => !string.IsNullOrWhiteSpace(ApiAnahtari);
}
