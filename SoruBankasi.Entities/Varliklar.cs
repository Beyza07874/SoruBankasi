namespace SoruBankasi.Entities;

// Sabit değerler tek bir yerde tutulur (yazım hatasını önler)
public static class Roller
{
    public const string Ogretmen = "Ogretmen";
    public const string Ogrenci = "Ogrenci";
}

public static class SoruTipleri
{
    public const string CoktanSecmeli = "CoktanSecmeli";
    public const string AcikUclu = "AcikUclu";

    public static readonly string[] Tumu = { CoktanSecmeli, AcikUclu };
}

// Bir öğrencinin sınav kaydının (Sonuc) durumu (9. hafta)
public static class SonucDurumlari
{
    public const string DevamEdiyor = "DevamEdiyor";          // Sınav başladı, teslim edilmedi
    public const string OnayBekliyor = "OnayBekliyor";        // Teslim edildi, açık uçlu cevaplar öğretmen onayı bekliyor
    public const string Tamamlandi = "Tamamlandi";            // Bütün puanlar kesinleşti
}

// Açık uçlu ön puanın nereden geldiği (10. hafta)
public static class AiKaynaklari
{
    public const string Llm = "LLM";                          // Yapay zekâ API'si
    public const string AnahtarKelime = "AnahtarKelime";      // API yoksa / hata verirse yedek yöntem
}

// Bir sorunun tahmini zorluğunun nereden geldiği (11. hafta)
public static class ZorlukKaynaklari
{
    public const string GecmisVeri = "GecmisVeri";            // Öğrenci cevaplarından hesaplanan güçlük indeksi (en güvenilir)
    public const string Llm = "LLM";                          // Yeterli veri yokken yapay zekâ tahmini
    public const string Kural = "Kural";                      // Veri de API de yoksa basit kural (metin uzunluğu, şık / nokta sayısı)
}

public class Kullanici
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ParolaHash { get; set; } = string.Empty;
    public string Rol { get; set; } = Roller.Ogrenci;

    // Kaba kuvvet saldırısına karşı hesap kilidi (5. hafta)
    public int BasarisizGirisSayisi { get; set; }
    public DateTime? KilitBitis { get; set; }

    public ICollection<Soru> Sorular { get; set; } = new List<Soru>();
    public ICollection<Sinav> Sinavlar { get; set; } = new List<Sinav>();
    public ICollection<Sonuc> Sonuclar { get; set; } = new List<Sonuc>();
}

public class Kazanim
{
    public int Id { get; set; }
    public string Kod { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public string Ders { get; set; } = string.Empty;

    // N-N: Bu kazanımı ölçen sorular (SoruKazanim ara tablosu üzerinden)
    public ICollection<SoruKazanim> SoruKazanimlar { get; set; } = new List<SoruKazanim>();
}

public class Soru
{
    public int Id { get; set; }
    public int OgretmenId { get; set; }
    public string Metin { get; set; } = string.Empty;
    public string Tip { get; set; } = SoruTipleri.CoktanSecmeli;
    public int Zorluk { get; set; } = 1;   // 1 = kolay, 2 = orta, 3 = zor

    // Açık uçlu sorularda beklenen cevabın ana noktaları (AI ön değerlendirmede kullanılacak)
    public string? AnahtarNoktalar { get; set; }

    public Kullanici Ogretmen { get; set; } = null!;

    // N-N: Bir soru birden çok kazanımı ölçebilir (6. hafta)
    public ICollection<SoruKazanim> SoruKazanimlar { get; set; } = new List<SoruKazanim>();
    public ICollection<Secenek> Secenekler { get; set; } = new List<Secenek>();
    public ICollection<SinavSoru> SinavSorular { get; set; } = new List<SinavSoru>();
    public ICollection<Cevap> Cevaplar { get; set; } = new List<Cevap>();

    // ---- 11. hafta: zorluk tahmini (madde analizi) ----
    // Bu alanlar sadece ÖNERİDİR. Sorunun asıl zorluğu yukarıdaki "Zorluk" alanıdır;
    // öğretmen "Bankaya uygula" derse tahmin Zorluk'a yazılır.
    public decimal? GuclukIndeksi { get; set; }                 // p = ortalama başarı oranı (0 = kimse yapamadı, 1 = herkes yaptı)
    public decimal? AyirtEdicilikIndeksi { get; set; }          // r = üst grup başarısı − alt grup başarısı (-1 ... 1)
    public int ZorlukVeriSayisi { get; set; }                   // Hesapta kullanılan (kesinleşmiş) cevap sayısı
    public int? TahminiZorluk { get; set; }                     // 1 = kolay, 2 = orta, 3 = zor
    public string? ZorlukTahminKaynagi { get; set; }            // ZorlukKaynaklari
    public string? ZorlukTahminGerekcesi { get; set; }
    public DateTime? ZorlukTahminTarihi { get; set; }

    // Yapay zekânın verdiği son tahmin ayrıca saklanır: sonradan yeterli cevap birikince
    // "AI doğru tahmin etmiş mi?" diye veriyle karşılaştırılır (tahmin doğrulama).
    public int? AiZorlukTahmini { get; set; }
}

// N-N ara tablo: SORU <-> KAZANIM (birleşik birincil anahtar: SoruId + KazanimId)
public class SoruKazanim
{
    public int SoruId { get; set; }
    public int KazanimId { get; set; }

    public Soru Soru { get; set; } = null!;
    public Kazanim Kazanim { get; set; } = null!;
}

public class Secenek
{
    public int Id { get; set; }
    public int SoruId { get; set; }
    public string Metin { get; set; } = string.Empty;
    public bool DogruMu { get; set; }

    public Soru Soru { get; set; } = null!;
}

public class Sinav
{
    public int Id { get; set; }
    public int OgretmenId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public DateTime Tarih { get; set; }
    public int SureDk { get; set; }

    // Rastgele seçimde kullanılan tohum (seed): aynı tohum + aynı havuz = aynı sınav (7. hafta)
    public int Tohum { get; set; }

    public Kullanici Ogretmen { get; set; } = null!;
    public ICollection<SinavSoru> SinavSorular { get; set; } = new List<SinavSoru>();
    public ICollection<Sonuc> Sonuclar { get; set; } = new List<Sonuc>();
}

// N-N ara tablo: SINAV <-> SORU. İlişkiye ait bilgiler (sıra, puan) de burada.
public class SinavSoru
{
    public int SinavId { get; set; }
    public int SoruId { get; set; }
    public int SiraNo { get; set; }
    public int Puan { get; set; }

    public Sinav Sinav { get; set; } = null!;
    public Soru Soru { get; set; } = null!;
}

public class Sonuc
{
    public int Id { get; set; }
    public int SinavId { get; set; }
    public int OgrenciId { get; set; }

    // Kesinleşmiş puanların toplamı. Açık uçlu cevaplar onay beklerken bu puan henüz son puan değildir (Durum'a bak).
    public decimal ToplamPuan { get; set; }

    // ---- 9. hafta: sınav uygulama ----
    public DateTime BaslangicTarihi { get; set; }
    public DateTime? TeslimTarihi { get; set; }                 // null = henüz teslim edilmedi
    public string Durum { get; set; } = SonucDurumlari.DevamEdiyor;

    public Sinav Sinav { get; set; } = null!;
    public Kullanici Ogrenci { get; set; } = null!;
    public ICollection<Cevap> Cevaplar { get; set; } = new List<Cevap>();
}

public class Cevap
{
    public int Id { get; set; }
    public int SonucId { get; set; }
    public int SoruId { get; set; }

    // Çoktan seçmelide seçilen şık; açık uçluda veya boş bırakılırsa null (9. hafta)
    public int? SecenekId { get; set; }

    // Açık uçlu cevap metni
    public string VerilenCevap { get; set; } = string.Empty;

    // KESİN puan. Açık uçlu cevapta öğretmen onaylayana kadar null kalır (AI puanı buraya yazılmaz!)
    public decimal? Puan { get; set; }

    // ---- 10. hafta: AI ön değerlendirme (sadece ÖNERİ) ----
    public decimal? AiOnPuan { get; set; }
    public decimal? AiKuralPuani { get; set; }                  // Anahtar kelime kontrolünün puanı (tutarlılık kontrolü)
    public string? AiGeriBildirim { get; set; }
    public string? AiKarsilananNoktalar { get; set; }           // Karşılanan anahtar noktaların sırası: "1,3"
    public string? AiKaynak { get; set; }                       // AiKaynaklari.Llm / AnahtarKelime
    public string? AiUyari { get; set; }                        // Öğretmene uyarı (API hatası, tutarsızlık...)
    public DateTime? AiTarihi { get; set; }

    // ---- 10. hafta: öğretmen onayı (nihai karar) ----
    public bool OgretmenOnayladi { get; set; }
    public string? OgretmenNotu { get; set; }
    public DateTime? OnayTarihi { get; set; }

    // ---- 11. hafta: yarı otomatik (toplu) değerlendirme ----
    // true = öğretmen bu cevabı tek tek değil, toplu değerlendirme ekranında onayladı (şeffaflık için tutulur)
    public bool TopluOnay { get; set; }

    public Sonuc Sonuc { get; set; } = null!;
    public Soru Soru { get; set; } = null!;
    public Secenek? Secenek { get; set; }
}

// YAPAY ZEKÂ KULLANIM GÜNLÜĞÜ (10. hafta)
// Uygulamanın LLM API'sine yaptığı her çağrı kaydedilir: ne gönderildi, ne geldi, başarılı mı, ne kadar sürdü.
// Öğrencinin adı API'ye gönderilmez, bu yüzden burada da yoktur.
public class AiKullanimKaydi
{
    public int Id { get; set; }
    public DateTime Tarih { get; set; }
    public string Islem { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Istem { get; set; } = string.Empty;
    public string? Yanit { get; set; }
    public bool Basarili { get; set; }
    public string? HataMesaji { get; set; }
    public int SureMs { get; set; }
    public int? CevapId { get; set; }

    // 11. hafta: zorluk tahmini çağrılarında hangi soru için sorulduğu
    public int? SoruId { get; set; }

    // Bu çağrıyı hangi öğretmenin işlemi başlattı (günlükte her öğretmen sadece kendi kayıtlarını görür)
    public int? OgretmenId { get; set; }
}
