using SoruBankasi.Business;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Açık uçlu cevapta anahtar nokta (rubrik) kontrolü — AI yokken kullanılan yedek yöntem (10. hafta)
public class AnahtarNoktaPuanlayiciTestleri
{
    [Fact]
    public void Ayir_NoktaliVirgulVeSatirSonuIleBoler()
    {
        var noktalar = AnahtarNoktaPuanlayici.Ayir("mekanik: hareket; optik: ışık\ntermodinamik: ısı ;  ");
        Assert.Equal(new[] { "mekanik: hareket", "optik: ışık", "termodinamik: ısı" }, noktalar);
    }

    [Fact]
    public void Ayir_BosVeyaNull_BosListe()
    {
        Assert.Empty(AnahtarNoktaPuanlayici.Ayir(null));
        Assert.Empty(AnahtarNoktaPuanlayici.Ayir("  ;  \n "));
    }

    [Fact]
    public void Kelimeler_TurkceBuyukHarfleriDogruKucultur()
    {
        // "I" → "ı", "İ" → "i" olmalı (ToLowerInvariant olsaydı "ISI" → "isi" olurdu ve eşleşme bozulurdu)
        var kelimeler = AnahtarNoktaPuanlayici.Kelimeler("ISI ve İŞ");
        Assert.Contains("ısı", kelimeler);
        Assert.DoesNotContain("isi", kelimeler);
    }

    [Fact]
    public void TurkceEkler_KokSayesindeEslesir()
    {
        var noktalar = AnahtarNoktaPuanlayici.Ayir("optik: ışık; mekanik: hareket ve kuvvet");
        var karsilanan = AnahtarNoktaPuanlayici.KarsilananNoktalar("Optik ışığı inceler. Mekanik ise hareketleri ve kuvvetleri.", noktalar);
        Assert.Equal(new List<int> { 1, 2 }, karsilanan);
    }

    [Fact]
    public void AlakasizCevap_HicNoktaKarsilanmaz()
    {
        var noktalar = AnahtarNoktaPuanlayici.Ayir("optik: ışık; termodinamik: ısı ve sıcaklık");
        var karsilanan = AnahtarNoktaPuanlayici.KarsilananNoktalar("Bilmiyorum hocam.", noktalar);
        Assert.Empty(karsilanan);
    }

    [Theory]
    [InlineData(2, 4, 20, 10)]    // yarısı → yarı puan
    [InlineData(0, 3, 30, 0)]
    [InlineData(3, 3, 30, 30)]
    [InlineData(1, 3, 10, 3)]     // 3,33 → 3 (yuvarlama)
    [InlineData(2, 3, 10, 7)]     // 6,67 → 7
    [InlineData(5, 3, 30, 30)]    // Sınır: karşılanan > toplam olamaz → en fazla tam puan
    public void PuanHesapla_OranliVeYuvarlanmis(int karsilanan, int toplam, int maks, int beklenen)
    {
        Assert.Equal(beklenen, AnahtarNoktaPuanlayici.PuanHesapla(karsilanan, toplam, maks));
    }

    [Fact]
    public void PuanHesapla_NoktaYoksa_Sifir()   // Sıfıra bölme hatası olmamalı
    {
        Assert.Equal(0, AnahtarNoktaPuanlayici.PuanHesapla(0, 0, 20));
    }

    [Fact]
    public void SiraMetni_IleriGeriDonusum()
    {
        string metin = AnahtarNoktaPuanlayici.SiraMetni(new[] { 3, 1 });
        Assert.Equal("1,3", metin);
        Assert.True(AnahtarNoktaPuanlayici.SiralariOku(metin).SetEquals(new[] { 1, 3 }));
        Assert.Empty(AnahtarNoktaPuanlayici.SiralariOku("x, -2, 0"));   // Bozuk değerler yok sayılır
    }
}
