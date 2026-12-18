using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Otomatik sınavın soru seçme algoritması (7. hafta)
public class SoruSeciciTestleri
{
    // Yardımcı: istenen zorluk ve kazanımlarla soru havuzu üretir
    private static List<Soru> Havuz(params (int Id, int Zorluk, int[] Kazanimlar)[] sorular) =>
        sorular.Select(s => new Soru
        {
            Id = s.Id,
            Zorluk = s.Zorluk,
            SoruKazanimlar = s.Kazanimlar.Select(k => new SoruKazanim { SoruId = s.Id, KazanimId = k }).ToList()
        }).ToList();

    private static List<Soru> BuyukHavuz()
    {
        var liste = new List<(int, int, int[])>();
        int id = 1;
        foreach (int kazanim in new[] { 10, 20, 30 })
            for (int zorluk = 1; zorluk <= 3; zorluk++)
                for (int i = 0; i < 3; i++)
                    liste.Add((id++, zorluk, new[] { kazanim }));
        return Havuz(liste.ToArray());
    }

    [Fact]
    public void AyniTohum_AyniSinaviUretir()
    {
        var (a, hataA) = SoruSecici.Sec(BuyukHavuz(), new() { 10, 20, 30 }, 2, 2, 2, tohum: 1234);
        var (b, hataB) = SoruSecici.Sec(BuyukHavuz(), new() { 10, 20, 30 }, 2, 2, 2, tohum: 1234);

        Assert.Null(hataA);
        Assert.Null(hataB);
        Assert.Equal(a.Select(s => s.Id).ToList(), b.Select(s => s.Id).ToList());
    }

    [Fact]
    public void SorularTekrarlanmaz_BirdenCokKazanimliSoruDahil()
    {
        // 1 numaralı soru iki kazanımda da var: iki kez seçilmemeli
        var havuz = Havuz((1, 1, new[] { 10, 20 }), (2, 1, new[] { 10 }), (3, 1, new[] { 20 }), (4, 1, new[] { 20 }));
        var (secilen, hata) = SoruSecici.Sec(havuz, new() { 10, 20 }, 4, 0, 0, tohum: 7);

        Assert.Null(hata);
        Assert.Equal(4, secilen.Count);
        Assert.Equal(secilen.Count, secilen.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void ZorlukKotalariAynenUygulanir()
    {
        var (secilen, hata) = SoruSecici.Sec(BuyukHavuz(), new() { 10, 20, 30 }, 3, 2, 1, tohum: 99);

        Assert.Null(hata);
        Assert.Equal(3, secilen.Count(s => s.Zorluk == 1));
        Assert.Equal(2, secilen.Count(s => s.Zorluk == 2));
        Assert.Equal(1, secilen.Count(s => s.Zorluk == 3));
    }

    [Fact]
    public void KazanimDengesi_HerKazanimdanSoruGelir()
    {
        var (secilen, hata) = SoruSecici.Sec(BuyukHavuz(), new() { 10, 20, 30 }, 1, 1, 1, tohum: 5);

        Assert.Null(hata);
        var kazanimlar = secilen.SelectMany(s => s.SoruKazanimlar.Select(sk => sk.KazanimId)).Distinct().ToList();
        Assert.Equal(3, kazanimlar.Count);   // Round-robin: 3 soru, 3 farklı kazanım
    }

    [Fact]
    public void SinavKagidiKolaydanZoraSiralanir()
    {
        var (secilen, _) = SoruSecici.Sec(BuyukHavuz(), new() { 10, 20, 30 }, 2, 2, 2, tohum: 11);
        Assert.Equal(secilen.OrderBy(s => s.Zorluk).Select(s => s.Id).ToList(), secilen.Select(s => s.Id).ToList());
    }

    [Fact]
    public void YeterliSoruYoksa_AnlasilirHataDoner()   // Sınır durumu (edge case)
    {
        var havuz = Havuz((1, 3, new[] { 10 }), (2, 3, new[] { 10 }));
        var (secilen, hata) = SoruSecici.Sec(havuz, new() { 10 }, 0, 0, 5, tohum: 1);

        Assert.Empty(secilen);
        Assert.NotNull(hata);
        Assert.Contains("zor", hata);
    }

    [Fact]
    public void BosHavuz_HataDoner()
    {
        var (secilen, hata) = SoruSecici.Sec(new List<Soru>(), new() { 10 }, 1, 0, 0, tohum: 1);
        Assert.Empty(secilen);
        Assert.NotNull(hata);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(50)]
    public void PuanlarToplami100Olur(int soruSayisi)
    {
        var puanlar = SoruSecici.PuanlariDagit(soruSayisi);

        Assert.Equal(soruSayisi, puanlar.Count);
        Assert.Equal(100, puanlar.Sum());
        Assert.True(puanlar.Max() - puanlar.Min() <= 1);   // Puanlar adil: en fazla 1 puan fark
    }
}
