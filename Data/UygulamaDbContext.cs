using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class UygulamaDbContext : IdentityDbContext<UygulamaKullanicisi>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();

    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();

    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();

    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();

    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();

    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();

    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();

    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UygulamaKullanicisi>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(120).IsRequired();
        });

        builder.Entity<Klinik>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(120).IsRequired();
            e.Property(x => x.Adres).HasMaxLength(250).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(30).IsRequired();
            e.Property(x => x.Eposta).HasMaxLength(120).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(600).IsRequired();
        });

        builder.Entity<KlinikCalismaSaati>(e =>
        {
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.CalismaSaatleri)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.KlinikId, x.Gun }).IsUnique();
        });

        builder.Entity<Hizmet>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(80).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(400).IsRequired();
            e.Property(x => x.Ucret).HasPrecision(10, 2);
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.Hizmetler)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.KlinikId, x.Ad }).IsUnique();
        });

        builder.Entity<Veteriner>(e =>
        {
            e.Property(x => x.Unvan).HasMaxLength(80).IsRequired();
            e.Property(x => x.UzmanlikAlanlari).HasMaxLength(200).IsRequired();
            e.Property(x => x.Biyografi).HasMaxLength(600).IsRequired();
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.Veterinerler)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Kullanici)
                .WithOne(x => x.Veteriner)
                .HasForeignKey<Veteriner>(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.KullaniciId).IsUnique();
        });

        builder.Entity<VeterinerHizmet>(e =>
        {
            e.HasKey(x => new { x.VeterinerId, x.HizmetId });
            e.HasOne(x => x.Veteriner)
                .WithMany(x => x.Hizmetler)
                .HasForeignKey(x => x.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Hizmet)
                .WithMany(x => x.Veterinerler)
                .HasForeignKey(x => x.HizmetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Musaitlik>(e =>
        {
            e.HasOne(x => x.Veteriner)
                .WithMany(x => x.Musaitlikler)
                .HasForeignKey(x => x.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.VeterinerId, x.Gun }).IsUnique();
        });

        builder.Entity<EvcilHayvan>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(80).IsRequired();
            e.Property(x => x.Tur).HasMaxLength(40).IsRequired();
            e.Property(x => x.Irk).HasMaxLength(80).IsRequired();
            e.Property(x => x.Kilo).HasPrecision(5, 2);
            e.Property(x => x.FotografYolu).HasMaxLength(260);
            e.HasOne(x => x.Sahip)
                .WithMany(x => x.Hayvanlar)
                .HasForeignKey(x => x.SahipId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.SahipId);
        });

        builder.Entity<AsiKaydi>(e =>
        {
            e.Property(x => x.AsiAdi).HasMaxLength(80).IsRequired();
            e.Property(x => x.NotMetni).HasMaxLength(400);
            e.HasOne(x => x.EvcilHayvan)
                .WithMany(x => x.AsiKayitlari)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Randevu>(e =>
        {
            e.Property(x => x.Ucret).HasPrecision(10, 2);
            e.Property(x => x.KararNotu).HasMaxLength(400);
            e.Property(x => x.MuayeneNotu).HasMaxLength(1000);
            e.HasOne(x => x.EvcilHayvan)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hizmet)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Veteriner)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.VeterinerId, x.Baslangic });
        });
    }
}
