using SoruBankasi.Business;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Yapay zekâdan gelen yanıtın çözümlenmesi — "hatalı çıktı yönetimi" (10-11. hafta)
// LLM her zaman beklenen biçimde cevap vermez. Bozuk yanıt uygulamayı çökertmemeli,
// istisna fırlatıp yedek yönteme (anahtar kelime / kural) geçilmesini sağlamalı.
public class YapayZekaYanitiTestleri
{
    [Fact]
    public void AcikUclu_GecerliJson_KarsilananNoktalarOkunur()
    {
        var s = AcikUcluDegerlendirmeService.YanitiCozumle(
            "{\"maddeler\":[{\"no\":1,\"karsilandi\":true},{\"no\":2,\"karsilandi\":false},{\"no\":3,\"karsilandi\":true}],\"geri_bildirim\":\"İyi.\"}",
            noktaSayisi: 3);

        Assert.Equal(new List<int> { 1, 3 }, s.Karsilanan);
        Assert.Equal("İyi.", s.GeriBildirim);
    }

    [Fact]
    public void AcikUclu_KodBloguIcindekiJsonDaOkunur()
    {
        var s = AcikUcluDegerlendirmeService.YanitiCozumle(
            "İşte değerlendirme:\n```json\n{\"maddeler\":[{\"no\":2,\"karsilandi\":true}]}\n```", noktaSayisi: 2);
        Assert.Equal(new List<int> { 2 }, s.Karsilanan);
    }

    [Fact]
    public void AcikUclu_UydurmaNumaralarYokSayilir()
    {
        // 3 nokta var ama model 7 ve 0 numaralı nokta uydurmuş, 1'i iki kez yazmış
        var s = AcikUcluDegerlendirmeService.YanitiCozumle(
            "{\"maddeler\":[{\"no\":7,\"karsilandi\":true},{\"no\":0,\"karsilandi\":true},{\"no\":1,\"karsilandi\":true},{\"no\":1,\"karsilandi\":true}]}",
            noktaSayisi: 3);
        Assert.Equal(new List<int> { 1 }, s.Karsilanan);
    }

    [Theory]
    [InlineData("Üzgünüm, bu cevabı değerlendiremem.")]   // JSON yok
    [InlineData("{\"puan\": 10}")]                         // 'maddeler' yok
    [InlineData("{\"maddeler\": [ {\"no\": 1, ")]          // yarım kalmış JSON
    public void AcikUclu_BozukYanit_IstisnaFirlatir(string yanit)
    {
        Assert.Throws<FormatException>(() => AcikUcluDegerlendirmeService.YanitiCozumle(yanit, 3));
    }

    [Theory]
    [InlineData("{\"zorluk\":3,\"gerekce\":\"Analiz gerektiriyor.\"}", 3)]
    [InlineData("{\"zorluk\":\"1\"}", 1)]                  // sayı metin olarak gelse de kabul
    public void Zorluk_GecerliYanit(string yanit, int beklenen)
    {
        var (seviye, gerekce) = ZorlukTahminService.YanitiCozumle(yanit);
        Assert.Equal(beklenen, seviye);
        Assert.StartsWith("Yapay zekâ tahmini", gerekce);
    }

    [Theory]
    [InlineData("{\"zorluk\":5}")]      // 1-3 dışı
    [InlineData("{\"zorluk\":\"zor\"}")] // sayı değil
    [InlineData("{\"seviye\":2}")]      // alan adı yanlış
    [InlineData("orta")]                // JSON değil
    public void Zorluk_GecersizYanit_IstisnaFirlatir(string yanit)
    {
        Assert.Throws<FormatException>(() => ZorlukTahminService.YanitiCozumle(yanit));
    }
}
