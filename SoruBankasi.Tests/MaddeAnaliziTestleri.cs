using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Madde analizi – güçlük ve ayırt edicilik indeksi (11. hafta)
public class MaddeAnaliziTestleri
{
    private static List<MaddeVerisi> Veri(params (decimal soru, decimal sinav)[] v) =>
        v.Select(x => new MaddeVerisi(x.soru, x.sinav)).ToList();

    [Fact]
    public void VeriYoksa_TahminYok()
    {
        var s = MaddeAnalizi.Hesapla(new List<MaddeVerisi>());
        Assert.Equal(0, s.VeriSayisi);
        Assert.Null(s.Gucluk);
        Assert.Null(s.Seviye);
    }

    [Fact]
    public void AzVeri_GuclukHesaplanir_AmaSeviyeVerilmez()
    {
        // 4 cevap < EnAzVeri (5): oran gösterilir ama zorluk "tahmin" edilmez
        var s = MaddeAnalizi.Hesapla(Veri((1, .9m), (1, .8m), (0, .3m), (1, .7m)));
        Assert.Equal(0.75m, s.Gucluk);
        Assert.Null(s.Seviye);
        Assert.Null(s.AyirtEdicilik);
    }

    [Fact]
    public void GuclukIndeksi_OrtalamaBasariOranidir()
    {
        // 5 öğrenciden 4'ü doğru yaptı → p = 0,80 → kolay
        var s = MaddeAnalizi.Hesapla(Veri((1, .9m), (1, .8m), (1, .6m), (1, .5m), (0, .2m)));
        Assert.Equal(0.80m, s.Gucluk);
        Assert.Equal(1, s.Seviye);
    }

    [Theory]
    [InlineData("0.70", 1)]   // Sınır değerler: 0,70 kolaydır
    [InlineData("0.69", 2)]
    [InlineData("0.40", 2)]   // 0,40 ortadır
    [InlineData("0.39", 3)]
    [InlineData("0", 3)]
    [InlineData("1", 1)]
    public void SeviyeEsikleri(string p, int beklenen)
    {
        Assert.Equal(beklenen, MaddeAnalizi.SeviyeBul(decimal.Parse(p, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void AyirtEdicilik_IyiSoruPozitif()
    {
        // Sınavda başarılı olanlar bu soruyu yapmış, zayıflar yapamamış → r yüksek
        var s = MaddeAnalizi.Hesapla(Veri(
            (1, .95m), (1, .90m), (1, .80m), (1, .70m), (0, .60m),
            (0, .40m), (0, .30m), (0, .20m)));
        Assert.Equal(8, s.VeriSayisi);
        Assert.Equal(1.00m, s.AyirtEdicilik);   // üst 2: 1,1 · alt 2: 0,0 → 1 − 0
        Assert.Equal("İyi", MaddeAnalizi.AyirtEdicilikYorumu(s.AyirtEdicilik));
    }

    [Fact]
    public void AyirtEdicilik_NegatifSoruTespitEdilir()
    {
        // Zayıf öğrenciler yapmış, güçlüler yapamamış → cevap anahtarı hatalı olabilir
        var s = MaddeAnalizi.Hesapla(Veri(
            (0, .95m), (0, .90m), (0, .80m), (1, .70m), (1, .60m),
            (1, .40m), (1, .30m), (1, .20m)));
        Assert.True(s.AyirtEdicilik < 0);
        Assert.StartsWith("Negatif", MaddeAnalizi.AyirtEdicilikYorumu(s.AyirtEdicilik));
    }

    [Fact]
    public void AralikDisiOranlar_SinirlandirilirVeHesapBozulmaz()
    {
        var s = MaddeAnalizi.Hesapla(Veri((2, 1), (-1, 0), (1, .5m), (0, .5m), (1, .5m)));
        Assert.InRange(s.Gucluk!.Value, 0m, 1m);
        Assert.Equal(0.60m, s.Gucluk);   // 1 + 0 + 1 + 0 + 1 = 3 / 5
    }

    [Fact]
    public void Kural_KisaIkiSikliSoru_Kolay()
    {
        var (seviye, _) = MaddeAnalizi.KuralIleTahmin(SoruTipleri.CoktanSecmeli, "2 asal mıdır?", 2, 0);
        Assert.Equal(1, seviye);
    }

    [Fact]
    public void Kural_UzunAcikUcluCokNoktali_Zor()
    {
        var (seviye, gerekce) = MaddeAnalizi.KuralIleTahmin(SoruTipleri.AcikUclu, new string('a', 250), 0, 4);
        Assert.Equal(3, seviye);
        Assert.Contains("açık uçlu", gerekce);
    }
}
