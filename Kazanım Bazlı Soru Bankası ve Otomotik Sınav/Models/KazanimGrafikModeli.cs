using SoruBankasi.Business;

namespace Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;

// _KazanimGrafigi parça görünümünün modeli (12. hafta)
// Karsilastirma: her kazanım için ikinci bir değer (ör. öğrenci raporunda sınıf ortalaması) — çubuğun üzerinde çizgiyle gösterilir
public record KazanimGrafikModeli(
    List<KazanimBasarisi> Kazanimlar,
    Dictionary<int, decimal?>? Karsilastirma = null,
    string? KarsilastirmaAdi = null);
