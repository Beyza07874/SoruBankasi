using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace SoruBankasi.Business;

// KAZANIM RAPORUNU PDF OLARAK DIŞA AKTARMA (12. hafta) — QuestPDF
// Bölümler: başlık + özet bilgiler · yorum (AI / kural) · kazanım tablosu (çubuk grafikli) · öğrenci × kazanım tablosu
public class RaporPdfService
{
    private const string Font = "Arial";   // Türkçe karakterleri (ğ, ş, ı, İ...) içeren font

    // Öğrenci tablosunda en fazla bu kadar kazanım sütunu gösterilir (A4 dikey sayfaya sığsın)
    private const int TablodaEnFazlaKazanim = 8;

    public byte[] Olustur(SinavRaporu sr, string ozet)
    {
        var r = sr.Rapor;

        var belge = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text(sr.Sinav.Baslik + " – Kazanım Raporu").FontSize(15).Bold();
                    col.Item().Text(
                        $"Sınav tarihi: {sr.Sinav.Tarih:dd.MM.yyyy}   ·   Teslim eden: {sr.TeslimEden}   ·   Tamamlanan: {sr.Tamamlanan}   ·   " +
                        $"Sınıf ortalaması: {(sr.SinifOrtalamasi?.ToString("0.#") ?? "-")} / {sr.ToplamPuan}")
                        .FontSize(9).FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(4).LineHorizontal(1);
                });

                page.Content().PaddingVertical(8).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Column(c =>
                    {
                        c.Item().Text("Değerlendirme ve öneriler").Bold();
                        c.Item().Text(ozet);
                    });

                    if (r.EksikVeri > 0)
                        col.Item().Text($"Not: {r.EksikVeri} açık uçlu cevap öğretmen onayı beklediği için hesaba katılmadı.")
                            .FontSize(9).FontColor(Colors.Orange.Darken2);

                    if (r.BosMu)
                    {
                        col.Item().Text("Henüz kesinleşmiş sonuç yok.");
                        return;
                    }

                    // ---- Kazanım tablosu ----
                    col.Item().Text("Kazanım bazlı başarı").FontSize(12).Bold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(70);   // kod
                            c.RelativeColumn(3);    // açıklama
                            c.ConstantColumn(40);   // soru
                            c.RelativeColumn(2);    // çubuk
                            c.ConstantColumn(45);   // %
                            c.ConstantColumn(70);   // düzey
                        });

                        table.Header(h =>
                        {
                            h.Cell().Element(Baslik).Text("Kazanım");
                            h.Cell().Element(Baslik).Text("Açıklama");
                            h.Cell().Element(Baslik).Text("Soru");
                            h.Cell().Element(Baslik).Text("Başarı");
                            h.Cell().Element(Baslik).Text("%");
                            h.Cell().Element(Baslik).Text("Düzey");
                        });

                        foreach (var k in r.Kazanimlar)
                        {
                            table.Cell().Element(Hucre).Text(k.Kod);
                            table.Cell().Element(Hucre).Text(k.Aciklama).FontSize(9);
                            table.Cell().Element(Hucre).AlignCenter().Text(k.SoruSayisi.ToString());
                            table.Cell().Element(Hucre).AlignMiddle().Element(c => Cubuk(c, k.Yuzde));
                            table.Cell().Element(Hucre).AlignRight().Text(k.Yuzde?.ToString("0.#") ?? "-");
                            table.Cell().Element(Hucre).Text(KazanimHesaplayici.Duzey(k.Yuzde));
                        }
                    });

                    // ---- Öğrenci × kazanım ----
                    var gosterilen = r.Kazanimlar.Take(TablodaEnFazlaKazanim).ToList();
                    col.Item().PaddingTop(6).Text("Öğrenci bazlı başarı (%)").FontSize(12).Bold();
                    if (r.Kazanimlar.Count > gosterilen.Count)
                        col.Item().Text($"Sayfaya sığması için ilk {gosterilen.Count} kazanım gösterildi; tamamı CSV dosyasında.")
                            .FontSize(8).FontColor(Colors.Grey.Darken1);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            foreach (var _ in gosterilen) c.RelativeColumn(1);
                            c.RelativeColumn(1);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Element(Baslik).Text("Öğrenci");
                            foreach (var k in gosterilen) h.Cell().Element(Baslik).AlignCenter().Text(k.Kod).FontSize(8);
                            h.Cell().Element(Baslik).AlignCenter().Text("Genel");
                        });

                        foreach (var o in r.Ogrenciler)
                        {
                            table.Cell().Element(Hucre).Text(o.OgrenciAdi);
                            foreach (var k in gosterilen)
                            {
                                var y = o.KazanimYuzdeleri.GetValueOrDefault(k.KazanimId);
                                table.Cell().Element(Hucre).AlignCenter().Text(y?.ToString("0") ?? "-")
                                    .FontColor(y >= KazanimHesaplayici.KazanildiEsigi ? Colors.Green.Darken2
                                             : y >= KazanimHesaplayici.KismenEsigi ? Colors.Orange.Darken3
                                             : y != null ? Colors.Red.Darken2
                                             : Colors.Grey.Darken1);
                            }
                            table.Cell().Element(Hucre).AlignCenter().Text(o.GenelYuzde?.ToString("0") ?? "-").Bold();
                        }
                    });

                    col.Item().Text("Düzey: %70 ve üstü kazanıldı · %50–70 kısmen · %50 altı kazanılamadı.")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });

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

    // Yatay çubuk: dolu kısım başarı yüzdesi kadar
    private static void Cubuk(IContainer container, decimal? yuzde)
    {
        float dolu = (float)Math.Clamp(yuzde ?? 0, 0, 100);
        container.Height(8).Row(row =>
        {
            // Renk eşikleri ekrandaki grafikle aynı: yeşil ≥ %70, turuncu %50–70, kırmızı < %50
            if (dolu > 0)
                row.RelativeItem(dolu).Background(
                    yuzde >= KazanimHesaplayici.KazanildiEsigi ? Colors.Green.Medium
                    : yuzde >= KazanimHesaplayici.KismenEsigi ? Colors.Orange.Medium
                    : Colors.Red.Medium);
            if (dolu < 100) row.RelativeItem(100 - dolu).Background(Colors.Grey.Lighten3);
        });
    }

    private static IContainer Baslik(IContainer c) =>
        c.Background(Colors.Grey.Lighten3).Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(4).DefaultTextStyle(x => x.Bold());

    private static IContainer Hucre(IContainer c) =>
        c.Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(4);
}
