using Microsoft.EntityFrameworkCore;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// ENTEGRASYON TESTİ: Sınav uygulama + AI ön değerlendirme + öğretmen onayı (9-11. haftalar)
// Akış: Başlat → Teslim → (AI öneri) → Onay → Sonuç kesinleşir
public class SinavAkisiTestleri
{
    private static async Task<int> BaslatVeTeslimEt(TestVeritabani tv, OrnekSinav o, Kullanici ogrenci,
        int? secenekId, string acikCevap)
    {
        var (sonucId, hata) = await tv.Uygulama.BaslatAsync(o.Sinav.Id, ogrenci.Id);
        Assert.Null(hata);

        var secimler = new Dictionary<int, int>();
        if (secenekId != null) secimler[o.CoktanSecmeli.Id] = secenekId.Value;
        var acik = new Dictionary<int, string> { [o.AcikUclu.Id] = acikCevap };

        var (teslimHatasi, _) = await tv.Uygulama.TeslimEtAsync(sonucId!.Value, ogrenci.Id, secimler, acik);
        Assert.Null(teslimHatasi);
        return sonucId.Value;
    }

    [Fact]
    public async Task Baslat_IkiKezCagrilinca_AyniKayitDoner()   // Sayfa yenilenince yeni kayıt açılmamalı
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);

        var (ilk, _) = await tv.Uygulama.BaslatAsync(o.Sinav.Id, o.Ogrenciler[0].Id);
        var (ikinci, _) = await tv.Uygulama.BaslatAsync(o.Sinav.Id, o.Ogrenciler[0].Id);

        Assert.Equal(ilk, ikinci);
        using var db = tv.YeniBaglam();
        Assert.Equal(1, await db.Sonuclar.CountAsync());
    }

    [Fact]
    public async Task Teslim_DogruSik_TamPuan_AcikUcluOnayBekler()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);

        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik ışığı inceler.");

        using var db = tv.YeniBaglam();
        var sonuc = await db.Sonuclar.Include(s => s.Cevaplar).FirstAsync(s => s.Id == sonucId);
        Assert.Equal(SonucDurumlari.OnayBekliyor, sonuc.Durum);
        Assert.Equal(60, sonuc.ToplamPuan);                                       // Sadece kesin puanlar
        Assert.Equal(2, sonuc.Cevaplar.Count);                                   // Her soru için kayıt var
        Assert.Null(sonuc.Cevaplar.Single(c => c.SoruId == o.AcikUclu.Id).Puan);  // Açık uçlu henüz kesin değil
    }

    [Fact]
    public async Task Teslim_BaskaSorununSikki_GonderilirseSifirSayilir()   // Form elle değiştirilirse
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);

        // Var olmayan / başka soruya ait bir şık Id'si gönderiliyor
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], 999_999, "");

        using var db = tv.YeniBaglam();
        var mc = await db.Cevaplar.SingleAsync(c => c.SonucId == sonucId && c.SoruId == o.CoktanSecmeli.Id);
        Assert.Null(mc.SecenekId);
        Assert.Equal(0, mc.Puan);
    }

    [Fact]
    public async Task Teslim_HepsiBos_SifirVeTamamlandi()   // Boş sınav = 0 puan, onay beklemez
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);

        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], null, "   ");

        using var db = tv.YeniBaglam();
        var sonuc = await db.Sonuclar.FirstAsync(s => s.Id == sonucId);
        Assert.Equal(SonucDurumlari.Tamamlandi, sonuc.Durum);
        Assert.Equal(0, sonuc.ToplamPuan);
    }

    [Fact]
    public async Task Teslim_IkinciKez_Reddedilir()   // Geri tuşu / çift tıklama koruması
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "a");

        var (hata, _) = await tv.Uygulama.TeslimEtAsync(sonucId, o.Ogrenciler[0].Id, new(), new());

        Assert.NotNull(hata);
        using var db = tv.YeniBaglam();
        Assert.Equal(2, await db.Cevaplar.CountAsync());   // Cevaplar ikinci kez eklenmedi
    }

    [Fact]
    public async Task Teslim_BaskaOgrencininKaydi_Reddedilir()   // Yetkisiz erişim
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        var (sonucId, _) = await tv.Uygulama.BaslatAsync(o.Sinav.Id, o.Ogrenciler[0].Id);

        var (hata, _) = await tv.Uygulama.TeslimEtAsync(sonucId!.Value, o.Ogrenciler[1].Id, new(), new());

        Assert.Equal("Sınav kaydı bulunamadı.", hata);
    }

    [Fact]
    public async Task AiOnerisi_OnaysizNotaYansimaz()   // AI puanı nihai sayılmaz (10. hafta)
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik ışığı inceler. Termodinamik ısı ve sıcaklık.");

        await tv.Degerlendirme.SonucIcinOnDegerlendirmeAsync(sonucId);

        using var db = tv.YeniBaglam();
        var acik = await db.Cevaplar.SingleAsync(c => c.SonucId == sonucId && c.SoruId == o.AcikUclu.Id);
        Assert.Equal(40, acik.AiOnPuan);                        // İki nokta da karşılandı → öneri tam puan
        Assert.Equal(AiKaynaklari.AnahtarKelime, acik.AiKaynak); // API anahtarı yok → yedek yöntem
        Assert.Null(acik.Puan);                                  // Ama kesin puan YOK
        var sonuc = await db.Sonuclar.FirstAsync(s => s.Id == sonucId);
        Assert.Equal(60, sonuc.ToplamPuan);
        Assert.Equal(SonucDurumlari.OnayBekliyor, sonuc.Durum);
    }

    [Fact]
    public async Task OgretmenOnayi_PuaniKesinlestirir_SonucTamamlanir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik ışık.");
        int cevapId = tv.YeniBaglam().Cevaplar.Single(c => c.SonucId == sonucId && c.SoruId == o.AcikUclu.Id).Id;

        var hata = await tv.Degerlendirme.OnaylaAsync(cevapId, o.Ogretmen.Id, 25, "Termodinamiği unutma.");

        Assert.Null(hata);
        using var db = tv.YeniBaglam();
        var sonuc = await db.Sonuclar.FirstAsync(s => s.Id == sonucId);
        Assert.Equal(85, sonuc.ToplamPuan);
        Assert.Equal(SonucDurumlari.Tamamlandi, sonuc.Durum);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(41)]
    public async Task OgretmenOnayi_AralikDisiPuan_Reddedilir(int puan)
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik.");
        int cevapId = tv.YeniBaglam().Cevaplar.Single(c => c.SonucId == sonucId && c.SoruId == o.AcikUclu.Id).Id;

        var hata = await tv.Degerlendirme.OnaylaAsync(cevapId, o.Ogretmen.Id, puan, null);

        Assert.Equal("Puan 0 ile 40 arasında olmalı.", hata);
    }

    [Fact]
    public async Task OgretmenOnayi_BaskaOgretmen_Yapamaz()   // Sahiplik kontrolü
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        int sonucId = await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik.");
        int cevapId = tv.YeniBaglam().Cevaplar.Single(c => c.SonucId == sonucId && c.SoruId == o.AcikUclu.Id).Id;

        var hata = await tv.Degerlendirme.OnaylaAsync(cevapId, o.BaskaOgretmen.Id, 10, null);

        Assert.Equal("Cevap bulunamadı.", hata);
    }

    [Fact]
    public async Task TopluOnay_SecilenleriKesinlestirir_DigerleriniBekletir()   // 11. hafta
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 3);
        var sonucIdler = new List<int>();
        foreach (var ogr in o.Ogrenciler)
        {
            int id = await BaslatVeTeslimEt(tv, o, ogr, o.Dogru.Id, "Optik ışığı inceler.");
            await tv.Degerlendirme.SonucIcinOnDegerlendirmeAsync(id);
            sonucIdler.Add(id);
        }

        var gruplar = await tv.Degerlendirme.TopluListeAsync(o.Ogretmen.Id, o.Sinav.Id);
        var grup = Assert.Single(gruplar);              // Tek soru (açık uçlu) altında gruplandı
        Assert.Equal(3, grup.Cevaplar.Count);
        Assert.Equal(40, grup.MaksimumPuan);

        // İlk iki öğrenciyi onayla: biri AI önerisiyle (20), diğeri öğretmenin değiştirdiği puanla (30)
        var c0 = grup.Cevaplar[0].Id;
        var c1 = grup.Cevaplar[1].Id;
        var (onaylanan, hatalar) = await tv.Degerlendirme.TopluOnaylaAsync(o.Ogretmen.Id,
            new Dictionary<int, int> { [c0] = 20, [c1] = 30 }, new List<int> { c0, c1 });

        Assert.Equal(2, onaylanan);
        Assert.Empty(hatalar);

        using var db = tv.YeniBaglam();
        var onaylananlar = await db.Cevaplar.Where(c => c.Id == c0 || c.Id == c1).ToListAsync();
        Assert.All(onaylananlar, c => Assert.True(c.OgretmenOnayladi && c.TopluOnay));
        Assert.Equal(1, await db.Sonuclar.CountAsync(s => s.Durum == SonucDurumlari.OnayBekliyor));   // 3. öğrenci hâlâ bekliyor
        Assert.Equal(2, await db.Sonuclar.CountAsync(s => s.Durum == SonucDurumlari.Tamamlandi));
    }

    [Fact]
    public async Task TopluOnay_PuanGirilmeyenVeAralikDisiAtlanir()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db, ogrenciSayisi: 2);
        foreach (var ogr in o.Ogrenciler)
            await BaslatVeTeslimEt(tv, o, ogr, o.Dogru.Id, "Optik.");
        var idler = tv.YeniBaglam().Cevaplar.Where(c => c.SoruId == o.AcikUclu.Id).Select(c => c.Id).ToList();

        var (onaylanan, hatalar) = await tv.Degerlendirme.TopluOnaylaAsync(o.Ogretmen.Id,
            new Dictionary<int, int> { [idler[0]] = 99 },   // aralık dışı; ikincinin puanı hiç yok
            idler);

        Assert.Equal(0, onaylanan);
        Assert.Equal(2, hatalar.Count);
    }

    [Fact]
    public async Task TopluOnay_BaskaOgretmeninCevabi_Onaylanamaz()
    {
        using var tv = new TestVeritabani();
        var o = OrnekSinav.Olustur(tv.Db);
        await BaslatVeTeslimEt(tv, o, o.Ogrenciler[0], o.Dogru.Id, "Optik.");
        int cevapId = tv.YeniBaglam().Cevaplar.Single(c => c.SoruId == o.AcikUclu.Id).Id;

        var (onaylanan, hatalar) = await tv.Degerlendirme.TopluOnaylaAsync(o.BaskaOgretmen.Id,
            new Dictionary<int, int> { [cevapId] = 10 }, new List<int> { cevapId });

        Assert.Equal(0, onaylanan);
        Assert.Single(hatalar);
        Assert.False(tv.YeniBaglam().Cevaplar.Single(c => c.Id == cevapId).OgretmenOnayladi);
    }
}
