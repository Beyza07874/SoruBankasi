using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoruBankasi.Business;
using SoruBankasi.Data;
using SoruBankasi.Entities;

namespace SoruBankasi.Tests;

// ENTEGRASYON TESTLERİ İÇİN VERİTABANI
// Her test kendi boş veritabanıyla başlar: bellek içi SQLite (dosya oluşturmaz, test bitince silinir).
// Gerçek bir SQL veritabanı olduğu için benzersiz indeks, yabancı anahtar gibi kısıtlar da test edilmiş olur.
// Not: Uygulama SQL Server kullanır; şema migration yerine EnsureCreated ile oluşturulur.
public sealed class TestVeritabani : IDisposable
{
    private readonly SqliteConnection _baglanti;
    private readonly DbContextOptions<AppDbContext> _secenekler;

    public AppDbContext Db { get; }

    public TestVeritabani()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();   // Bağlantı açık kaldıkça bellekteki veritabanı yaşar
        _secenekler = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_baglanti).Options;
        Db = new AppDbContext(_secenekler);
        Db.Database.EnsureCreated();
    }

    // Kaydın gerçekten veritabanına yazıldığını görmek için TAZE bir bağlam (önbellekteki nesneler karışmasın)
    public AppDbContext YeniBaglam() => new(_secenekler);

    // ---------- Servisler (AI anahtarı YOK → anahtar kelime yöntemi, internete çıkılmaz) ----------
    public YapayZekaAyarlari Ayar { get; } = new() { ApiAnahtari = null };
    public LlmIstemcisi Llm => new(new HttpClient(), Db, Ayar);
    public SinavUygulamaService Uygulama => new(Db);
    public DegerlendirmeService Degerlendirme => new(Db, new AcikUcluDegerlendirmeService(Llm, Db));
    public ZorlukTahminService Zorluk => new(Db, Llm);
    public KazanimAnaliziService Analiz => new(Db, Llm);

    public void Dispose()
    {
        Db.Dispose();
        _baglanti.Dispose();
    }
}

// Testlerde tekrar tekrar kullanılan örnek sınav:
//   1. soru çoktan seçmeli (60 puan, kazanım K1)
//   2. soru açık uçlu      (40 puan, kazanım K2, 2 anahtar nokta)
public class OrnekSinav
{
    public Kullanici Ogretmen { get; private set; } = null!;
    public Kullanici BaskaOgretmen { get; private set; } = null!;
    public List<Kullanici> Ogrenciler { get; } = new();
    public Kazanim K1 { get; private set; } = null!;
    public Kazanim K2 { get; private set; } = null!;
    public Soru CoktanSecmeli { get; private set; } = null!;
    public Soru AcikUclu { get; private set; } = null!;
    public Secenek Dogru { get; private set; } = null!;
    public Secenek Yanlis { get; private set; } = null!;
    public Sinav Sinav { get; private set; } = null!;

    public static OrnekSinav Olustur(AppDbContext db, int ogrenciSayisi = 1)
    {
        var o = new OrnekSinav();
        o.Ogretmen = new Kullanici { AdSoyad = "Test Öğretmen", Email = "ogretmen@test.com", ParolaHash = "x", Rol = Roller.Ogretmen };
        o.BaskaOgretmen = new Kullanici { AdSoyad = "Başka Öğretmen", Email = "baska@test.com", ParolaHash = "x", Rol = Roller.Ogretmen };
        db.Kullanicilar.AddRange(o.Ogretmen, o.BaskaOgretmen);
        for (int i = 1; i <= ogrenciSayisi; i++)
        {
            var ogr = new Kullanici { AdSoyad = $"Öğrenci {i:00}", Email = $"ogrenci{i}@test.com", ParolaHash = "x", Rol = Roller.Ogrenci };
            o.Ogrenciler.Add(ogr);
            db.Kullanicilar.Add(ogr);
        }

        o.K1 = new Kazanim { Kod = "K1", Ders = "Fizik", Aciklama = "Birinci kazanım" };
        o.K2 = new Kazanim { Kod = "K2", Ders = "Fizik", Aciklama = "İkinci kazanım" };
        db.Kazanimlar.AddRange(o.K1, o.K2);

        o.Dogru = new Secenek { Metin = "Optik", DogruMu = true };
        o.Yanlis = new Secenek { Metin = "Genetik" };
        o.CoktanSecmeli = new Soru
        {
            Ogretmen = o.Ogretmen, Tip = SoruTipleri.CoktanSecmeli, Zorluk = 1,
            Metin = "Hangisi fiziğin alt alanıdır?",
            Secenekler = new List<Secenek> { o.Dogru, o.Yanlis },
            SoruKazanimlar = new List<SoruKazanim> { new() { Kazanim = o.K1 } }
        };
        o.AcikUclu = new Soru
        {
            Ogretmen = o.Ogretmen, Tip = SoruTipleri.AcikUclu, Zorluk = 3,
            Metin = "Fiziğin iki alt alanını açıklayınız.",
            AnahtarNoktalar = "optik: ışık; termodinamik: ısı ve sıcaklık",
            SoruKazanimlar = new List<SoruKazanim> { new() { Kazanim = o.K2 } }
        };
        db.Sorular.AddRange(o.CoktanSecmeli, o.AcikUclu);

        o.Sinav = new Sinav
        {
            Ogretmen = o.Ogretmen, Baslik = "Test Sınavı", Tarih = DateTime.Today, SureDk = 30, Tohum = 1,
            SinavSorular = new List<SinavSoru>
            {
                new() { Soru = o.CoktanSecmeli, SiraNo = 1, Puan = 60 },
                new() { Soru = o.AcikUclu, SiraNo = 2, Puan = 40 }
            }
        };
        db.Sinavlar.Add(o.Sinav);
        db.SaveChanges();
        return o;
    }
}
