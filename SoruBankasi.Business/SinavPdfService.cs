using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// SINAVI PDF OLARAK DIŞA AKTARMA (9. hafta) — QuestPDF kütüphanesi
//
// Şablon üç bölümden oluşur:
//   Header  → sınav başlığı, tarih / süre / toplam puan, ad-soyad ve numara alanı
//   Content → numaralı sorular, puanları, şıklar (açık uçluda cevap kutusu)
//   Footer  → "Sayfa X / Y"
// İstenirse son sayfaya cevap anahtarı eklenir.
//
// TÜRKÇE KARAKTER: QuestPDF metni Unicode (UTF-8) işler; Türkçe harfleri içeren bir font (Arial) seçildi.
// Bu yüzden ğ, ü, ş, ı, İ, ö, ç bozulmaz.
public class SinavPdfService
{
    private const string Font = "Arial";
    private const string Harfler = "ABCDE";

    // sinav: SinavService.DetayAsync ile yüklenmiş olmalı (sorular + şıklar)
    public byte[] Olustur(Sinav sinav, bool cevapAnahtari)
    {
        var sorular = sinav.SinavSorular.OrderBy(ss => ss.SiraNo).ToList();
        if (sorular.Count == 0)
            throw new InvalidOperationException("Sınavda hiç soru yok, PDF oluşturulamaz.");

        var belge = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(11));

                page.Header().Element(c => Baslik(c, sinav, sorular));
                page.Content().PaddingVertical(10).Element(c => Sorular(c, sorular, cevapAnahtari));
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Sayfa ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return belge.GeneratePdf();
    }

    private static void Baslik(IContainer container, Sinav sinav, List<SinavSoru> sorular)
    {
        container.Column(col =>
        {
            col.Item().AlignCenter().Text(sinav.Baslik).FontSize(16).Bold();
            col.Item().AlignCenter().Text(
                $"Tarih: {sinav.Tarih:dd.MM.yyyy HH:mm}   ·   Süre: {sinav.SureDk} dk   ·   {sorular.Count} soru   ·   Toplam: {sorular.Sum(s => s.Puan)} puan")
                .FontSize(9).FontColor(Colors.Grey.Darken2);

            col.Item().PaddingTop(10).Row(row =>
            {
                row.RelativeItem().Text("Ad Soyad: ....................................................");
                row.ConstantItem(170).AlignRight().Text("Numara: .........................");
            });

            col.Item().PaddingTop(6).LineHorizontal(1);
        });
    }

    private static void Sorular(IContainer container, List<SinavSoru> sorular, bool cevapAnahtari)
    {
        container.Column(col =>
        {
            col.Spacing(12);

            foreach (var ss in sorular)
            {
                var soru = ss.Soru;

                // EnsureSpace: sayfanın dibinde yer yoksa soru bölünmeden yeni sayfaya geçer
                col.Item().EnsureSpace(110).Column(s =>
                {
                    s.Spacing(3);
                    s.Item().Text(t =>
                    {
                        t.Span($"{ss.SiraNo}) ").Bold();
                        t.Span(soru.Metin);
                        t.Span($"  ({ss.Puan} puan)").FontSize(9).FontColor(Colors.Grey.Darken1);
                    });

                    if (soru.Tip == SoruTipleri.CoktanSecmeli)
                    {
                        // Şık sırası ekrandaki sınav kâğıdıyla aynı (Id sırası)
                        var secenekler = soru.Secenekler.OrderBy(x => x.Id).ToList();
                        for (int i = 0; i < secenekler.Count && i < Harfler.Length; i++)
                            s.Item().PaddingLeft(15).Text($"{Harfler[i]}) {secenekler[i].Metin}");
                    }
                    else
                    {
                        // Açık uçlu: cevap yazılacak çerçeveli alan
                        s.Item().PaddingTop(4).Height(90).Border(0.5f).BorderColor(Colors.Grey.Lighten1);
                    }
                });
            }

            if (cevapAnahtari)
            {
                col.Item().PageBreak();
                col.Item().Text("CEVAP ANAHTARI").FontSize(14).Bold();
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(50);
                        c.RelativeColumn();
                    });

                    table.Header(h =>
                    {
                        h.Cell().Element(Hucre).Text("Soru").Bold();
                        h.Cell().Element(Hucre).Text("Cevap").Bold();
                    });

                    foreach (var ss in sorular)
                    {
                        table.Cell().Element(Hucre).Text(ss.SiraNo.ToString());
                        table.Cell().Element(Hucre).Text(DogruCevapMetni(ss.Soru));
                    }
                });
            }
        });
    }

    private static string DogruCevapMetni(Soru soru)
    {
        if (soru.Tip != SoruTipleri.CoktanSecmeli)
            return "Anahtar noktalar: " + (soru.AnahtarNoktalar ?? "-");

        var secenekler = soru.Secenekler.OrderBy(x => x.Id).ToList();
        int i = secenekler.FindIndex(x => x.DogruMu);
        return i >= 0 && i < Harfler.Length ? $"{Harfler[i]}) {secenekler[i].Metin}" : "-";
    }

    private static IContainer Hucre(IContainer c) =>
        c.Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(4);
}
