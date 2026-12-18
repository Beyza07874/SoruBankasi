using Microsoft.EntityFrameworkCore;
using SoruBankasi.Entities;

namespace SoruBankasi.Data;

// Sentetik (örnek) veri: veritabanı boşsa bir kere eklenir.
// Kişiler uydurmadır, gerçek kişisel veri İÇERMEZ (KVKK).
public static class DbSeeder
{
    private const string OrnekParola = "Deneme.1234";

    public static void Seed(AppDbContext db)
    {
        // Eski kayıtlarda düz metin parola kaldıysa hash'le
        var hashsizler = db.Kullanicilar.Where(k => !k.ParolaHash.StartsWith("$2")).ToList();
        foreach (var k in hashsizler)
            k.ParolaHash = BCrypt.Net.BCrypt.HashPassword(OrnekParola);
        if (hashsizler.Count > 0)
            db.SaveChanges();

        if (db.Kullanicilar.Any()) return; // zaten veri varsa tekrar ekleme

        var ogretmen = new Kullanici { AdSoyad = "Ayşe Yılmaz", Email = "ogretmen@ornek.com", ParolaHash = BCrypt.Net.BCrypt.HashPassword(OrnekParola), Rol = Roller.Ogretmen };
        var ogrenci1 = new Kullanici { AdSoyad = "Mehmet Kaya", Email = "ogrenci1@ornek.com", ParolaHash = BCrypt.Net.BCrypt.HashPassword(OrnekParola), Rol = Roller.Ogrenci };
        var ogrenci2 = new Kullanici { AdSoyad = "Zeynep Demir", Email = "ogrenci2@ornek.com", ParolaHash = BCrypt.Net.BCrypt.HashPassword(OrnekParola), Rol = Roller.Ogrenci };
        db.Kullanicilar.AddRange(ogretmen, ogrenci1, ogrenci2);

        var k1 = new Kazanim { Kod = "M.9.1.1", Ders = "Matematik", Aciklama = "Önermeleri ve doğruluk değerlerini açıklar." };
        var k2 = new Kazanim { Kod = "M.9.2.1", Ders = "Matematik", Aciklama = "Kümelerle ilgili temel kavramları açıklar." };
        var k3 = new Kazanim { Kod = "F.9.1.1", Ders = "Fizik", Aciklama = "Fizik biliminin alt alanlarını açıklar." };
        var k4 = new Kazanim { Kod = "T.9.1.1", Ders = "Türk Dili ve Edebiyatı", Aciklama = "Metnin konusunu ve ana fikrini belirler." };
        db.Kazanimlar.AddRange(k1, k2, k3, k4);

        // Yardımcı: çoktan seçmeli soru (ilk şık doğru şıktır, kayıtta karıştırılır)
        Soru CS(Kazanim[] kazanimlar, int zorluk, string metin, string dogru, params string[] yanlislar)
        {
            var secenekler = yanlislar.Select(y => new Secenek { Metin = y }).ToList();
            // Doğru şıkkı her zaman A olmasın: metin uzunluğuna göre sabit bir yere koy
            int yer = metin.Length % (secenekler.Count + 1);
            secenekler.Insert(yer, new Secenek { Metin = dogru, DogruMu = true });

            return new Soru
            {
                Ogretmen = ogretmen,
                Tip = SoruTipleri.CoktanSecmeli,
                Zorluk = zorluk,
                Metin = metin,
                Secenekler = secenekler,
                SoruKazanimlar = kazanimlar.Select(k => new SoruKazanim { Kazanim = k }).ToList()
            };
        }

        // Yardımcı: açık uçlu soru
        Soru AU(Kazanim[] kazanimlar, int zorluk, string metin, string anahtarNoktalar) => new()
        {
            Ogretmen = ogretmen,
            Tip = SoruTipleri.AcikUclu,
            Zorluk = zorluk,
            Metin = metin,
            AnahtarNoktalar = anahtarNoktalar,
            SoruKazanimlar = kazanimlar.Select(k => new SoruKazanim { Kazanim = k }).ToList()
        };

        db.Sorular.AddRange(
            // M.9.1.1 — Önermeler
            CS(new[] { k1 }, 1, "\"2 bir asal sayıdır.\" önermesinin doğruluk değeri nedir?", "Doğru (1)", "Yanlış (0)"),
            CS(new[] { k1 }, 1, "Aşağıdakilerden hangisi bir önermedir?", "Ankara Türkiye'nin başkentidir.", "Kapıyı kapat!", "Saat kaç?", "Ne güzel bir gün!"),
            CS(new[] { k1 }, 2, "p: 3 > 5 önermesinin değili (olumsuzu) hangisidir?", "3 ≤ 5", "3 < 5", "3 ≥ 5", "5 ≠ 3"),
            CS(new[] { k1 }, 3, "p doğru, q yanlış ise (p ∧ q) önermesinin doğruluk değeri nedir?", "Yanlış (0)", "Doğru (1)"),

            // M.9.2.1 — Kümeler
            CS(new[] { k2 }, 1, "Hiç elemanı olmayan kümeye ne denir?", "Boş küme", "Evrensel küme", "Alt küme", "Sonlu küme"),
            CS(new[] { k2 }, 2, "A = {1, 2, 3} kümesinin eleman sayısı kaçtır?", "3", "2", "4", "6"),
            CS(new[] { k2 }, 2, "A = {a, b} kümesinin kaç alt kümesi vardır?", "4", "2", "3", "8"),
            CS(new[] { k2 }, 3, "s(A) = 4 olan bir kümenin 2 elemanlı alt küme sayısı kaçtır?", "6", "4", "8", "12"),

            // N-N örneği: aynı soru iki kazanımı birden ölçüyor (önerme + küme)
            CS(new[] { k1, k2 }, 2, "A = {x | x asal sayı ve x < 10} için \"s(A) = 4\" önermesinin doğruluk değeri nedir?", "Doğru (1)", "Yanlış (0)"),

            // F.9.1.1 — Fiziğin alt alanları
            CS(new[] { k3 }, 1, "Aşağıdakilerden hangisi fiziğin alt alanlarından biridir?", "Optik", "Genetik", "Jeoloji", "Botanik"),
            CS(new[] { k3 }, 1, "Isı ve sıcaklığı inceleyen fizik alt alanı hangisidir?", "Termodinamik", "Optik", "Mekanik", "Atom fiziği"),
            CS(new[] { k3 }, 2, "Elektrik akımı ile manyetizma arasındaki ilişkiyi inceleyen alan hangisidir?", "Elektromanyetizma", "Termodinamik", "Optik", "Katıhal fiziği"),
            AU(new[] { k3 }, 3, "Fiziğin üç alt alanını yazıp her birinin neyi incelediğini açıklayınız.",
               "mekanik: hareket ve kuvvet; optik: ışık; termodinamik: ısı ve sıcaklık; elektromanyetizma: elektrik ve manyetizma"),

            // T.9.1.1 — Konu ve ana fikir
            CS(new[] { k4 }, 1, "Yazarın okuyucuya vermek istediği temel mesaja ne denir?", "Ana fikir", "Konu", "Başlık", "Yardımcı fikir"),
            CS(new[] { k4 }, 2, "\"Metin neden söz ediyor?\" sorusunun cevabı aşağıdakilerden hangisidir?", "Konu", "Ana fikir", "Üslup", "Anlatıcı"),
            AU(new[] { k4 }, 3, "Bir metnin ana fikrini bulurken hangi adımları izlersiniz? Açıklayınız.",
               "konuyu belirleme; anahtar kelimeler; yazarın amacı; tek cümlelik özet")
        );

        db.SaveChanges();
    }

    // ---------------------------------------------------------------------------------
    // ÖRNEK SINAV SONUÇLARI (11-12. hafta demosu için)
    // Zorluk analizi ve kazanım raporlarının boş görünmemesi için sentetik öğrencilerle bir sınav ve sonuçları eklenir.
    // Sadece appsettings.Development.json'da "OrnekSonuclariEkle": true ise ve daha önce eklenmediyse çalışır.
    // Bütün kişiler UYDURMADIR (KVKK). Rastgelelik sabit tohumla yapılır → her kurulumda aynı veri oluşur.
    public const string OrnekSinavBasligi = "Örnek Sınav (sentetik veri)";

    public static void OrnekSonuclariEkle(AppDbContext db)
    {
        var ogretmen = db.Kullanicilar.FirstOrDefault(k => k.Email == "ogretmen@ornek.com");
        if (ogretmen == null) return;
        if (db.Sinavlar.Any(s => s.OgretmenId == ogretmen.Id && s.Baslik == OrnekSinavBasligi)) return;

        var sorular = db.Sorular
            .Where(s => s.OgretmenId == ogretmen.Id)
            .Include(s => s.Secenekler)
            .OrderBy(s => s.Zorluk).ThenBy(s => s.Id)
            .Take(20)
            .ToList();
        if (sorular.Count == 0) return;

        // Puanlar eşit dağıtılır, toplam 100 (SoruSecici.PuanlariDagit ile aynı kural)
        int taban = 100 / sorular.Count, kalan = 100 % sorular.Count;
        var sinav = new Sinav
        {
            OgretmenId = ogretmen.Id,
            Baslik = OrnekSinavBasligi,
            Tarih = DateTime.Today.AddDays(-7).AddHours(10),
            SureDk = 40,
            Tohum = 42,
            SinavSorular = sorular.Select((s, i) => new SinavSoru { SoruId = s.Id, SiraNo = i + 1, Puan = i < kalan ? taban + 1 : taban }).ToList()
        };
        db.Sinavlar.Add(sinav);

        // Sentetik öğrenciler (ogrenci1 / ogrenci2 bu sınava girmemiş olarak kalır, demoda kendileri girebilir)
        string hash = db.Kullanicilar.Where(k => k.Email == "ogrenci1@ornek.com").Select(k => k.ParolaHash).FirstOrDefault()
                      ?? BCrypt.Net.BCrypt.HashPassword(OrnekParola);
        // 12 öğrenci: 3'ü onay bekler → 9 tamamlanmış sonuç (ayırt edicilik için en az 8 gerekir)
        string[] adlar = { "Ali Çelik", "Elif Şahin", "Burak Öztürk", "Selin Aydın", "Emre Koç", "Derya Kılıç",
                           "Can Arslan", "Ece Doğan", "Mert Yıldız", "İrem Aksoy", "Kaan Polat", "Nisa Erdem" };
        var ogrenciler = new List<Kullanici>();
        for (int i = 0; i < adlar.Length; i++)
        {
            string eposta = $"ornek.ogrenci{i + 1}@ornek.com";
            var mevcut = db.Kullanicilar.FirstOrDefault(k => k.Email == eposta);
            if (mevcut == null)
            {
                mevcut = new Kullanici { AdSoyad = adlar[i], Email = eposta, ParolaHash = hash, Rol = Roller.Ogrenci };
                db.Kullanicilar.Add(mevcut);
            }
            ogrenciler.Add(mevcut);
        }

        var rastgele = new Random(42);
        for (int o = 0; o < ogrenciler.Count; o++)
        {
            // Öğrencinin "yeteneği" 0,25 ile 0,95 arasında: madde analizinde iyi ve zayıf öğrenci grupları oluşsun
            double yetenek = 0.25 + 0.70 * o / (ogrenciler.Count - 1);
            bool onayBekliyor = o >= ogrenciler.Count - 3;   // Son 3 öğrencinin açık uçlu cevapları onay bekler (toplu değerlendirme demosu)

            var baslangic = sinav.Tarih.AddMinutes(rastgele.Next(0, 5));
            var sonuc = new Sonuc
            {
                Sinav = sinav,
                Ogrenci = ogrenciler[o],
                BaslangicTarihi = baslangic,
                TeslimTarihi = baslangic.AddMinutes(20 + rastgele.Next(0, 18))
            };

            foreach (var ss in sinav.SinavSorular)
            {
                var soru = sorular.First(s => s.Id == ss.SoruId);
                // Zorluk etkisi: kolay soruda başarı şansı artar, zor soruda azalır
                double sans = Math.Clamp(yetenek + (soru.Zorluk == 1 ? 0.15 : soru.Zorluk == 3 ? -0.20 : 0) + (rastgele.NextDouble() - 0.5) * 0.2, 0.05, 0.95);

                if (soru.Tip == SoruTipleri.CoktanSecmeli)
                {
                    var dogru = soru.Secenekler.FirstOrDefault(x => x.DogruMu);
                    var yanlislar = soru.Secenekler.Where(x => !x.DogruMu).ToList();
                    Secenek? secilen = rastgele.NextDouble() < sans || yanlislar.Count == 0
                        ? dogru
                        : yanlislar[rastgele.Next(yanlislar.Count)];
                    sonuc.Cevaplar.Add(new Cevap
                    {
                        SoruId = soru.Id,
                        SecenekId = secilen?.Id,
                        VerilenCevap = string.Empty,
                        Puan = secilen?.DogruMu == true ? ss.Puan : 0
                    });
                }
                else
                {
                    // Açık uçlu: anahtar noktaların bir kısmını içeren sentetik cevap
                    var noktalar = (soru.AnahtarNoktalar ?? string.Empty)
                        .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                    var deginilen = noktalar.Where(_ => rastgele.NextDouble() < sans).ToList();
                    decimal puan = noktalar.Count == 0 ? 0 : Math.Round((decimal)ss.Puan * deginilen.Count / noktalar.Count, 0, MidpointRounding.AwayFromZero);

                    sonuc.Cevaplar.Add(new Cevap
                    {
                        SoruId = soru.Id,
                        VerilenCevap = deginilen.Count == 0 ? "Bilmiyorum." : string.Join(". ", deginilen) + ".",
                        Puan = onayBekliyor ? null : puan,
                        AiOnPuan = puan,
                        AiKuralPuani = puan,
                        AiKaynak = "AnahtarKelime",
                        AiGeriBildirim = "Örnek (sentetik) öneri: " + deginilen.Count + "/" + noktalar.Count + " anahtar noktaya değinilmiş.",
                        AiTarihi = sonuc.TeslimTarihi,
                        OgretmenOnayladi = !onayBekliyor,
                        OnayTarihi = onayBekliyor ? null : sonuc.TeslimTarihi?.AddDays(1)
                    });
                }
            }

            sonuc.ToplamPuan = sonuc.Cevaplar.Sum(c => c.Puan ?? 0);
            sonuc.Durum = sonuc.Cevaplar.Any(c => c.Puan == null) ? SonucDurumlari.OnayBekliyor : SonucDurumlari.Tamamlandi;
            db.Sonuclar.Add(sonuc);
        }

        db.SaveChanges();
    }
}
