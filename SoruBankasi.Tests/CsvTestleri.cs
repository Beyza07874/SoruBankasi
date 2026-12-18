using SoruBankasi.Business;

namespace SoruBankasi.Tests;

// BİRİM TESTİ: Raporun Excel'e (CSV) aktarılması (12. hafta)
public class CsvTestleri
{
    [Theory]
    [InlineData("Matematik", "Matematik")]
    [InlineData("a;b", "\"a;b\"")]                         // Ayırıcı (;) içeren alan tırnak içine alınır
    [InlineData("Ali \"Can\"", "\"Ali \"\"Can\"\"\"")]     // Tırnak içeren alan tırnaklanır, içteki tırnak ikilenir
    [InlineData("=1+1", "'=1+1")]                          // CSV / formül enjeksiyonu engellenir
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("", "")]
    public void AlanKacisi(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, KazanimAnaliziService.Csv(girdi));
    }

    [Fact]
    public void Null_BosMetinOlur()
    {
        Assert.Equal("", KazanimAnaliziService.Csv(null));
    }
}
