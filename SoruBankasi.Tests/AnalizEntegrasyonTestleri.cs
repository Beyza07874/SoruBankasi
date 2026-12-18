using Microsoft.EntityFrameworkCore;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// ENTEGRASYON TESTİ: Zorluk tahmini (11. hafta) ve kazanım raporu (12. hafta) gerçek veritabanı verisiyle
public class AnalizEntegrasyonTestleri
{
    // Her öğrenci sınava girer; dogruYapanSayisi kadarı çoktan seçmeliyi doğru yapar. Açık uçlu boş → 0 puan, onay beklemez.
    private static async Task SinaviCozdur(TestVeritabani tv, OrnekSinav o, int dogruYapanSayisi, string acikCevap = "")
    {
        for (int i = 0; i < o.Ogrenciler.Count; i++)
        {
            var ogr = o.Ogrenciler[i];
            var (sonucId, _) = await tv.Uygulama.BaslatAsync(o.Sinav.Id, ogr.Id);
            var secim = new Dictionary<int, int> { [o.CoktanSecmeli.Id] = i < dogruYapanSayisi ? o.Dogru.Id : o.Yanlis.Id };
            var acik = new Dictionary<int, string> { [o.AcikUclu.Id] = acikCevap };
            await tv.Uygulama.TeslimEtAsync(sonucId!.Value, ogr.Id, secim, acik);
        }
    }

    [Fact]
    public async Task ZorlukAnalizi_YeterliVeri_GecmisVeridenHesaplanir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 6);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 2);   // 6 kişiden 2'si doğru → p = 0,33 → zor

        var ozet = await tv.Zorluk.AnalizEtAsync(o.Ogretmen.Id);

        Assert.Equal(2, ozet.SoruSayisi);
        Assert.Equal(2, ozet.GecmisVeri);
        using var db = tv.YeniBaglam();
        var mc = await db.Sorular.FirstAsync(s => s.Id == o.CoktanSecmeli.Id);
        Assert.Equal(0.33m, mc.GuclukIndeksi);
        Assert.Equal(3, mc.TahminiZorluk);
        Assert.Equal(ZorlukKaynaklari.GecmisVeri, mc.ZorlukTahminKaynagi);
        Assert.Equal(6, mc.ZorlukVeriSayisi);
        Assert.Equal(1, mc.Zorluk);   // Öğretmen "uygula" demeden asıl zorluk DEĞİŞMEZ
    }

    [Fact]
    public async Task ZorlukAnalizi_VeriYoksa_KuralIleTahmin()   // API anahtarı yok → yapay zekâ yerine kural
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);

        var ozet = await tv.Zorluk.AnalizEtAsync(o.Ogretmen.Id);

        Assert.Equal(2, ozet.Kural);
        Assert.Equal(0, ozet.Llm);
        using var db = tv.YeniBaglam();
        Assert.All(await db.Sorular.ToListAsync(), s => Assert.Equal(ZorlukKaynaklari.Kural, s.ZorlukTahminKaynagi));
    }

    [Fact]
    public async Task VeriyeDayaliTahmin_BankayaUygulanir()   // "Sonuçların bankaya yansıması"
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 6);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 2);
        await tv.Zorluk.AnalizEtAsync(o.Ogretmen.Id);

        int guncellenen = await tv.Zorluk.VeriyeDayalilariUygulaAsync(o.Ogretmen.Id);

        Assert.Equal(1, guncellenen);   // Açık uçlu zaten "zor"du; sadece çoktan seçmeli kolay → zor oldu
        using var db = tv.YeniBaglam();
        Assert.Equal(3, (await db.Sorular.FirstAsync(s => s.Id == o.CoktanSecmeli.Id)).Zorluk);
    }

    [Fact]
    public async Task ZorlukUygula_BaskaOgretmeninSorusu_Reddedilir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        await tv.Zorluk.AnalizEtAsync(o.Ogretmen.Id);

        var hata = await tv.Zorluk.UygulaAsync(o.CoktanSecmeli.Id, o.BaskaOgretmen.Id);

        Assert.Equal("Soru bulunamadı.", hata);
    }

    [Fact]
    public async Task SinavRaporu_KazanimBasarisiDogruHesaplanir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 1);   // Öğrenci 1: 60 + 0 · Öğrenci 2: 0 + 0

        var rapor = await tv.Analiz.SinavRaporuAsync(o.Sinav.Id, o.Ogretmen.Id);

        Assert.NotNull(rapor);
        Assert.Equal(2, rapor!.Tamamlanan);
        Assert.Equal(30.0m, rapor.SinifOrtalamasi);
        Assert.Equal(100, rapor.ToplamPuan);
        var k1 = rapor.Rapor.Kazanimlar.Single(k => k.Kod == "K1");
        var k2 = rapor.Rapor.Kazanimlar.Single(k => k.Kod == "K2");
        Assert.Equal(50.0m, k1.Yuzde);   // 60 / 120
        Assert.Equal(0.0m, k2.Yuzde);    // 0 / 80
        Assert.Equal(2, rapor.Rapor.Ogrenciler.Count);
    }

    [Fact]
    public async Task SinavRaporu_OnayBekleyenler_EksikVeriOlarakGosterilir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 2, acikCevap: "Optik ışık.");   // açık uçlular onay bekler

        var rapor = await tv.Analiz.SinavRaporuAsync(o.Sinav.Id, o.Ogretmen.Id);

        Assert.Equal(2, rapor!.Rapor.EksikVeri);
        Assert.Equal(0, rapor.Tamamlanan);
        Assert.Null(rapor.SinifOrtalamasi);
        Assert.DoesNotContain(rapor.Rapor.Kazanimlar, k => k.Kod == "K2");   // K2 sadece açık uçluyla ölçülüyor → henüz veri yok
    }

    [Fact]
    public async Task Raporlar_SahiplikKontrolu()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 1);
        int sonucId = tv.YeniBaglam().Sonuclar.Single(s => s.OgrenciId == o.Ogrenciler[0].Id).Id;

        Assert.Null(await tv.Analiz.SinavRaporuAsync(o.Sinav.Id, o.BaskaOgretmen.Id));                  // başka öğretmen
        Assert.Null(await tv.Analiz.OgrenciRaporuAsync(sonucId, o.Ogrenciler[1].Id, ogretmenMi: false)); // başka öğrenci
        Assert.NotNull(await tv.Analiz.OgrenciRaporuAsync(sonucId, o.Ogrenciler[0].Id, ogretmenMi: false));
        Assert.NotNull(await tv.Analiz.OgrenciRaporuAsync(sonucId, o.Ogretmen.Id, ogretmenMi: true));
    }

    [Fact]
    public async Task CsvDisaAktarma_TurkceKarakterIcinBomVeAyiriciVar()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        await SinaviCozdur(tv, o, dogruYapanSayisi: 1);
        var rapor = await tv.Analiz.SinavRaporuAsync(o.Sinav.Id, o.Ogretmen.Id);

        byte[] csv = KazanimAnaliziService.CsvOlustur(rapor!);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, csv.Take(3).ToArray());   // UTF-8 BOM: Excel Türkçe karakterleri doğru gösterir
        string metin = System.Text.Encoding.UTF8.GetString(csv, 3, csv.Length - 3);
        Assert.Contains("Kazanım Kodu;Ders;Açıklama", metin);
        Assert.Contains("Öğrenci 01", metin);
    }
}
