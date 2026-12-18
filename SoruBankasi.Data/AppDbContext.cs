using Microsoft.EntityFrameworkCore;
using SoruBankasi.Entities;

namespace SoruBankasi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Kazanim> Kazanimlar => Set<Kazanim>();
    public DbSet<Soru> Sorular => Set<Soru>();
    public DbSet<SoruKazanim> SoruKazanimlar => Set<SoruKazanim>();
    public DbSet<Secenek> Secenekler => Set<Secenek>();
    public DbSet<Sinav> Sinavlar => Set<Sinav>();
    public DbSet<SinavSoru> SinavSorular => Set<SinavSoru>();
    public DbSet<Sonuc> Sonuclar => Set<Sonuc>();
    public DbSet<Cevap> Cevaplar => Set<Cevap>();
    public DbSet<AiKullanimKaydi> AiKullanimKayitlari => Set<AiKullanimKaydi>();   // 10. hafta

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------------- KISITLAR (uzunluk) ----------------
        modelBuilder.Entity<Kullanici>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.Rol).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<Kazanim>(e =>
        {
            e.Property(x => x.Kod).HasMaxLength(30).IsRequired();
            e.Property(x => x.Ders).HasMaxLength(100).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(500).IsRequired();
        });

        modelBuilder.Entity<Soru>(e =>
        {
            e.Property(x => x.Metin).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Tip).HasMaxLength(20).IsRequired();
            e.Property(x => x.AnahtarNoktalar).HasMaxLength(1000);
        });

        modelBuilder.Entity<Secenek>().Property(x => x.Metin).HasMaxLength(500).IsRequired();
        modelBuilder.Entity<Sinav>().Property(x => x.Baslik).HasMaxLength(200).IsRequired();

        // ---------------- İNDEKSLER ----------------

        // Email benzersiz olsun
        modelBuilder.Entity<Kullanici>()
            .HasIndex(x => x.Email)
            .IsUnique();

        // Aynı kazanım kodu iki kez olamaz (iş katmanında da kontrol ediliyor)
        modelBuilder.Entity<Kazanim>()
            .HasIndex(x => x.Kod)
            .IsUnique();

        // Soru bankasında tür ve zorluğa göre filtreleme sık yapılır
        modelBuilder.Entity<Soru>().HasIndex(x => x.Tip);
        modelBuilder.Entity<Soru>().HasIndex(x => x.Zorluk);

        // Bir öğrencinin bir sınavda tek sonucu olur
        modelBuilder.Entity<Sonuc>()
            .HasIndex(x => new { x.SinavId, x.OgrenciId })
            .IsUnique();

        // ---------------- N-N ARA TABLOLAR ----------------

        // SINAV <-> SORU: birleşik birincil anahtar (aynı soru bir sınavda iki kez olamaz)
        modelBuilder.Entity<SinavSoru>()
            .HasKey(x => new { x.SinavId, x.SoruId });

        // Sınavda kullanılan soru silinemesin (sınav bozulmasın)
        modelBuilder.Entity<SinavSoru>()
            .HasOne(x => x.Soru).WithMany(x => x.SinavSorular)
            .HasForeignKey(x => x.SoruId)
            .OnDelete(DeleteBehavior.Restrict);

        // SORU <-> KAZANIM: birleşik birincil anahtar
        modelBuilder.Entity<SoruKazanim>()
            .HasKey(x => new { x.SoruId, x.KazanimId });

        // Soru silinirse etiketleri de silinir
        modelBuilder.Entity<SoruKazanim>()
            .HasOne(x => x.Soru).WithMany(x => x.SoruKazanimlar)
            .HasForeignKey(x => x.SoruId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sorusu olan kazanım silinemez
        modelBuilder.Entity<SoruKazanim>()
            .HasOne(x => x.Kazanim).WithMany(x => x.SoruKazanimlar)
            .HasForeignKey(x => x.KazanimId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------------- İLİŞKİLER ----------------

        // Kullanıcı silinince bağlı kayıtlar otomatik silinmesin
        modelBuilder.Entity<Soru>()
            .HasOne(x => x.Ogretmen).WithMany(x => x.Sorular)
            .HasForeignKey(x => x.OgretmenId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sinav>()
            .HasOne(x => x.Ogretmen).WithMany(x => x.Sinavlar)
            .HasForeignKey(x => x.OgretmenId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sonuc>()
            .HasOne(x => x.Ogrenci).WithMany(x => x.Sonuclar)
            .HasForeignKey(x => x.OgrenciId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Cevap>()
            .HasOne(x => x.Soru).WithMany(x => x.Cevaplar)
            .HasForeignKey(x => x.SoruId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seçenek isteğe bağlı; SQL Server "birden fazla cascade yolu" hatası vermesin diye Restrict
        modelBuilder.Entity<Cevap>()
            .HasOne(x => x.Secenek).WithMany()
            .HasForeignKey(x => x.SecenekId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Ondalık alanların hassasiyeti
        modelBuilder.Entity<Sonuc>().Property(x => x.ToplamPuan).HasPrecision(6, 2);
        modelBuilder.Entity<Cevap>().Property(x => x.Puan).HasPrecision(6, 2);
        modelBuilder.Entity<Cevap>().Property(x => x.AiOnPuan).HasPrecision(6, 2);

        // ---------------- 9. HAFTA: SINAV UYGULAMA ----------------
        modelBuilder.Entity<Sonuc>().Property(x => x.Durum).HasMaxLength(20).IsRequired();

        // Açık uçlu cevap en fazla 4000 karakter (iş katmanında da kontrol ediliyor)
        modelBuilder.Entity<Cevap>().Property(x => x.VerilenCevap).HasMaxLength(4000);

        // Aynı sonuçta aynı soru iki kez cevaplanamaz
        modelBuilder.Entity<Cevap>()
            .HasIndex(x => new { x.SonucId, x.SoruId })
            .IsUnique();

        // ---------------- 10. HAFTA: AI ÖN DEĞERLENDİRME ----------------
        modelBuilder.Entity<Cevap>(e =>
        {
            e.Property(x => x.AiKuralPuani).HasPrecision(6, 2);
            e.Property(x => x.AiGeriBildirim).HasMaxLength(2000);
            e.Property(x => x.AiKarsilananNoktalar).HasMaxLength(200);
            e.Property(x => x.AiKaynak).HasMaxLength(20);
            e.Property(x => x.AiUyari).HasMaxLength(1000);
            e.Property(x => x.OgretmenNotu).HasMaxLength(1000);
        });

        modelBuilder.Entity<AiKullanimKaydi>(e =>
        {
            e.Property(x => x.Islem).HasMaxLength(100).IsRequired();
            e.Property(x => x.Model).HasMaxLength(100).IsRequired();
            e.Property(x => x.HataMesaji).HasMaxLength(1000);
            e.HasIndex(x => x.Tarih);
            e.HasIndex(x => x.OgretmenId);   // Günlük, öğretmene göre filtrelenir (11. hafta)
        });

        // ---------------- 11. HAFTA: ZORLUK TAHMİNİ ----------------
        modelBuilder.Entity<Soru>(e =>
        {
            // p ve r indeksleri 0,00 – 1,00 arası (r negatif olabilir): 3 basamak, 2'si ondalık yeter
            e.Property(x => x.GuclukIndeksi).HasPrecision(4, 2);
            e.Property(x => x.AyirtEdicilikIndeksi).HasPrecision(4, 2);
            e.Property(x => x.ZorlukTahminKaynagi).HasMaxLength(20);
            e.Property(x => x.ZorlukTahminGerekcesi).HasMaxLength(500);
        });
    }
}
