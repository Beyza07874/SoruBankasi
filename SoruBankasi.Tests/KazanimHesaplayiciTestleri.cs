using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Kazanım bazlı başarı hesabı (12. hafta) — "Hesaplar doğru" kontrol kriteri
public class KazanimHesaplayiciTestleri
{
    private static readonly Dictionary<int, Kazanim> Kazanimlar = new()
    {
        [1] = new Kazanim { Id = 1, Kod = "M.1", Ders = "Matematik", Aciklama = "Önermeler" },
        [2] = new Kazanim { Id = 2, Kod = "M.2", Ders = "Matematik", Aciklama = "Kümeler" }
    };

    private static KazanimCevapVerisi V(int ogrenci, int soru, int[] kazanimlar, decimal? puan, int maks) =>
        new(ogrenci, "Öğrenci " + ogrenci, soru, kazanimlar, puan, maks);

    [Fact]
    public void BasariYuzdesi_ToplamBoluToplamdir()
    {
        // M.1: 10 ve 15 puanlık iki soru, 2 öğrenci → alınabilecek 50. Alınan: 10 + 5 + 0 + 15 = 30 → %60
        var r = KazanimHesaplayici.Hesapla(new[]
        {
            V(1, 100, new[] { 1 }, 10, 10), V(1, 101, new[] { 1 }, 5, 15),
            V(2, 100, new[] { 1 }, 0, 10),  V(2, 101, new[] { 1 }, 15, 15)
        }, Kazanimlar);

        var k = Assert.Single(r.Kazanimlar);
        Assert.Equal(30, k.AlinanPuan);
        Assert.Equal(50, k.MaksimumPuan);
        Assert.Equal(60.0m, k.Yuzde);
        Assert.Equal(2, k.SoruSayisi);
        Assert.Equal("Kısmen", KazanimHesaplayici.Duzey(k.Yuzde));
    }

    [Fact]
    public void IkiKazanimliSoru_HerIkiKazanimaDaSayilir()
    {
        var r = KazanimHesaplayici.Hesapla(new[] { V(1, 100, new[] { 1, 2 }, 8, 10) }, Kazanimlar);

        Assert.Equal(2, r.Kazanimlar.Count);
        Assert.All(r.Kazanimlar, k => Assert.Equal(80.0m, k.Yuzde));
    }

    [Fact]
    public void OnayBekleyenCevap_HesabaGirmez_EksikVeriOlarakSayilir()
    {
        var r = KazanimHesaplayici.Hesapla(new[]
        {
            V(1, 100, new[] { 1 }, 10, 10),
            V(1, 101, new[] { 1 }, null, 20)    // açık uçlu, öğretmen onayı bekliyor
        }, Kazanimlar);

        Assert.Equal(1, r.EksikVeri);
        Assert.Equal(1, r.KullanilanCevap);
        Assert.Equal(100.0m, r.Kazanimlar[0].Yuzde);   // Bekleyen cevap 0 sayılsaydı %33 çıkardı (yanlış)
    }

    [Fact]
    public void OgrenciSatiri_KazanimVeGenelYuzde()
    {
        var r = KazanimHesaplayici.Hesapla(new[]
        {
            V(1, 100, new[] { 1 }, 10, 10),
            V(1, 200, new[] { 2 }, 0, 10)
        }, Kazanimlar);

        var o = Assert.Single(r.Ogrenciler);
        Assert.Equal(100.0m, o.KazanimYuzdeleri[1]);
        Assert.Equal(0.0m, o.KazanimYuzdeleri[2]);
        Assert.Equal(50.0m, o.GenelYuzde);
    }

    [Fact]
    public void BosVeri_BosRapor()
    {
        var r = KazanimHesaplayici.Hesapla(Array.Empty<KazanimCevapVerisi>(), Kazanimlar);
        Assert.True(r.BosMu);
        Assert.Contains("Henüz kesinleşmiş sonuç yok", KazanimHesaplayici.KuralOzeti(r));
    }

    [Fact]
    public void PuaniTanimsizSoru_SifiraBolmeYapmaz()
    {
        var r = KazanimHesaplayici.Hesapla(new[] { V(1, 100, new[] { 1 }, 0, 0) }, Kazanimlar);
        Assert.True(r.BosMu);
    }

    [Theory]
    [InlineData("70", "Kazanıldı", "success")]
    [InlineData("69.9", "Kısmen", "warning")]
    [InlineData("50", "Kısmen", "warning")]
    [InlineData("49.9", "Kazanılamadı", "danger")]
    public void DuzeyVeRenkEsikleri(string yuzde, string duzey, string renk)
    {
        decimal y = decimal.Parse(yuzde, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(duzey, KazanimHesaplayici.Duzey(y));
        Assert.Equal(renk, KazanimHesaplayici.Renk(y));
    }

    [Fact]
    public void KuralOzeti_ZayifKazanimiOnerir()
    {
        var r = KazanimHesaplayici.Hesapla(new[]
        {
            V(1, 100, new[] { 1 }, 9, 10),
            V(1, 200, new[] { 2 }, 2, 10)
        }, Kazanimlar);

        string ozet = KazanimHesaplayici.KuralOzeti(r);
        Assert.Contains("En başarılı kazanım M.1", ozet);
        Assert.Contains("en zayıf kazanım M.2", ozet);
        Assert.Contains("M.2 kazanımı sınıfın çoğunluğunca kazanılamadı", ozet);
    }
}
