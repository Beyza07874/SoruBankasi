using System.Text;
using SoruBankasi.Business;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// DUMAN TESTİ (smoke test): PDF'ler hatasız ve Türkçe karakterli içerikle üretilebiliyor mu? (9 ve 12. hafta)
public class PdfTestleri
{
    public PdfTestleri()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
    }

    private static Sinav TurkceSinav()
    {
        var soru1 = new Soru
        {
            Id = 1, Tip = SoruTipleri.CoktanSecmeli, Metin = "Işığı inceleyen alt alan hangisidir? (ğüşıöç İĞÜŞÖÇ)",
            Secenekler = new List<Secenek>
            {
                new() { Id = 1, Metin = "Optik", DogruMu = true },
                new() { Id = 2, Metin = "Termodinamik" }
            }
        };
        var soru2 = new Soru { Id = 2, Tip = SoruTipleri.AcikUclu, Metin = "Açıklayınız.", AnahtarNoktalar = "ışık; ısı" };
        return new Sinav
        {
            Id = 1, Baslik = "Fizik Sınavı – Şubat", Tarih = new DateTime(2026, 12, 1, 10, 0, 0), SureDk = 40,
            SinavSorular = new List<SinavSoru>
            {
                new() { SiraNo = 1, Puan = 50, Soru = soru1, SoruId = 1 },
                new() { SiraNo = 2, Puan = 50, Soru = soru2, SoruId = 2 }
            }
        };
    }

    private static bool PdfMi(byte[] dosya) =>
        dosya.Length > 1000 && Encoding.ASCII.GetString(dosya, 0, 4) == "%PDF";

    [Fact]
    public void SinavPdf_CevapAnahtarliVeAnahtarsizUretilir()
    {
        var servis = new SinavPdfService();
        Assert.True(PdfMi(servis.Olustur(TurkceSinav(), cevapAnahtari: false)));
        Assert.True(PdfMi(servis.Olustur(TurkceSinav(), cevapAnahtari: true)));
    }

    [Fact]
    public void SinavPdf_SorusuzSinav_AnlasilirHataVerir()
    {
        var bos = new Sinav { Baslik = "Boş" };
        var ex = Assert.Throws<InvalidOperationException>(() => new SinavPdfService().Olustur(bos, false));
        Assert.Contains("hiç soru yok", ex.Message);
    }

    [Fact]
    public void RaporPdf_Uretilir()
    {
        var kazanimlar = new Dictionary<int, Kazanim>
        {
            [1] = new() { Id = 1, Kod = "F.9.1.1", Ders = "Fizik", Aciklama = "Fiziğin alt alanlarını açıklar." }
        };
        var veri = new[]
        {
            new KazanimCevapVerisi(1, "Şükrü Işık", 1, new[] { 1 }, 40, 50),
            new KazanimCevapVerisi(2, "Gülşen Öz", 1, new[] { 1 }, 10, 50)
        };
        var rapor = new SinavRaporu(TurkceSinav(), KazanimHesaplayici.Hesapla(veri, kazanimlar), 2, 2, 50, 100);

        byte[] pdf = new RaporPdfService().Olustur(rapor, KazanimHesaplayici.KuralOzeti(rapor.Rapor));

        Assert.True(PdfMi(pdf));
    }
}
