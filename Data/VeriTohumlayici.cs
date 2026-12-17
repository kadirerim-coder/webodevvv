using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class VeriTohumlayici
{
    public static async Task TohumlaAsync(IServiceProvider servisler)
    {
        var roller = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Rol.Admin, Rol.Veteriner, Rol.Uye })
        {
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole(rol));
        }

        var kullanicilar = servisler.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var yapilandirma = servisler.GetRequiredService<IConfiguration>();
        var adminEposta = yapilandirma["Tohum:AdminEposta"] ?? "admin@sakarya.edu.tr";
        var adminSifre = yapilandirma["Tohum:AdminSifre"] ?? "sau";
        var adminAd = yapilandirma["Tohum:AdminAdSoyad"] ?? "Klinik Yöneticisi";

        if (await kullanicilar.FindByEmailAsync(adminEposta) is null)
        {
            var admin = new UygulamaKullanicisi
            {
                UserName = adminEposta,
                Email = adminEposta,
                EmailConfirmed = true,
                AdSoyad = adminAd
            };
            var adminSonuc = await kullanicilar.CreateAsync(admin, adminSifre);
            if (!adminSonuc.Succeeded)
                throw new InvalidOperationException(string.Join(" ", adminSonuc.Errors.Select(e => e.Description)));
            await kullanicilar.AddToRoleAsync(admin, Rol.Admin);
        }

        var db = servisler.GetRequiredService<UygulamaDbContext>();
        if (await db.Klinikler.AnyAsync())
            return;

        var klinik = new Klinik
        {
            Ad = "Vadi Patileri Veteriner Kliniği",
            Adres = "Arabacıalanı Mah. Üniversite Cad. No: 18 Serdivan / Sakarya",
            Telefon = "0264 555 01 48",
            Eposta = "bilgi@vadipatileri.com",
            Aciklama = "Vadi Patileri, Serdivan'da kedi, köpek ve küçük egzotik hayvanlar için muayene, aşı, cerrahi ve bakım hizmeti verir. Randevu saatleri hekimlerin gerçek müsaitliğine göre belirlenir.",
            CalismaSaatleri = GunAdlari.Sirali.Select(gun => new KlinikCalismaSaati
            {
                Gun = gun,
                Kapali = gun == DayOfWeek.Sunday,
                Acilis = gun == DayOfWeek.Saturday ? new TimeOnly(10, 0) : new TimeOnly(9, 0),
                Kapanis = gun == DayOfWeek.Saturday ? new TimeOnly(16, 0) : new TimeOnly(19, 0)
            }).ToList(),
            Hizmetler =
            [
                new Hizmet
                {
                    Ad = "Genel Muayene",
                    Aciklama = "Genel sağlık kontrolü, şikayet değerlendirmesi ve tedavi planı.",
                    SureDakika = 30,
                    Ucret = 750m,
                    Aktif = true
                },
                new Hizmet
                {
                    Ad = "Aşı Uygulama",
                    Aciklama = "Koruyucu aşı uygulaması ve sonraki doz tarihinin planlanması.",
                    SureDakika = 20,
                    Ucret = 450m,
                    Aktif = true
                },
                new Hizmet
                {
                    Ad = "Kısırlaştırma",
                    Aciklama = "Ameliyat öncesi değerlendirme ve kısırlaştırma işlemi.",
                    SureDakika = 90,
                    Ucret = 3500m,
                    Aktif = true
                },
                new Hizmet
                {
                    Ad = "Diş Temizliği",
                    Aciklama = "Diş taşı temizliği ve ağız içi muayene.",
                    SureDakika = 45,
                    Ucret = 1200m,
                    Aktif = true
                },
                new Hizmet
                {
                    Ad = "Tıraş ve Bakım",
                    Aciklama = "Tüy bakımı, tıraş ve temel hijyen uygulaması.",
                    SureDakika = 60,
                    Ucret = 650m,
                    Aktif = true
                }
            ]
        };

        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();

        await HekimEkleAsync(
            kullanicilar,
            db,
            klinik.Id,
            "Ayşe Demir",
            "ayse.demir@vadipatileri.com",
            "0532 000 11 21",
            "Veteriner Hekim",
            "Küçük hayvan, dermatoloji",
            "Kediler ve köpeklerde deri hastalıkları ile koruyucu hekimlik üzerine çalışır. Muayene, aşı ve diş bakımını yürütür.",
            ["Genel Muayene", "Aşı Uygulama", "Diş Temizliği", "Tıraş ve Bakım"],
            GunAdlari.Sirali.Where(g => g is >= DayOfWeek.Monday and <= DayOfWeek.Friday)
                .Select(g => (g, new TimeOnly(9, 0), new TimeOnly(17, 0))));

        await HekimEkleAsync(
            kullanicilar,
            db,
            klinik.Id,
            "Mehmet Kaya",
            "mehmet.kaya@vadipatileri.com",
            "0533 000 11 22",
            "Uzman Veteriner Hekim",
            "Cerrahi, egzotik hayvan",
            "Yumuşak doku cerrahisi ve egzotik hayvan muayenesi yapar. Kısırlaştırma ve diş temizliği randevularını üstlenir.",
            ["Genel Muayene", "Kısırlaştırma", "Diş Temizliği"],
            new (DayOfWeek Gun, TimeOnly Baslangic, TimeOnly Bitis)[]
            {
                (DayOfWeek.Monday, new TimeOnly(12, 0), new TimeOnly(19, 0)),
                (DayOfWeek.Tuesday, new TimeOnly(12, 0), new TimeOnly(19, 0)),
                (DayOfWeek.Wednesday, new TimeOnly(12, 0), new TimeOnly(19, 0)),
                (DayOfWeek.Thursday, new TimeOnly(12, 0), new TimeOnly(19, 0)),
                (DayOfWeek.Friday, new TimeOnly(12, 0), new TimeOnly(19, 0)),
                (DayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(16, 0))
            });
    }

    private static async Task HekimEkleAsync(
        UserManager<UygulamaKullanicisi> kullanicilar,
        UygulamaDbContext db,
        int klinikId,
        string adSoyad,
        string eposta,
        string telefon,
        string unvan,
        string uzmanlik,
        string biyografi,
        IEnumerable<string> hizmetAdlari,
        IEnumerable<(DayOfWeek Gun, TimeOnly Baslangic, TimeOnly Bitis)> saatler)
    {
        var kullanici = new UygulamaKullanicisi
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            AdSoyad = adSoyad,
            PhoneNumber = telefon
        };
        var sonuc = await kullanicilar.CreateAsync(kullanici, "sau");
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
        await kullanicilar.AddToRoleAsync(kullanici, Rol.Veteriner);

        var hizmetler = await db.Hizmetler.Where(h => h.KlinikId == klinikId).ToListAsync();
        var veteriner = new Veteriner
        {
            KlinikId = klinikId,
            KullaniciId = kullanici.Id,
            Unvan = unvan,
            UzmanlikAlanlari = uzmanlik,
            Biyografi = biyografi,
            Aktif = true
        };

        foreach (var ad in hizmetAdlari)
        {
            var hizmet = hizmetler.First(h => h.Ad == ad);
            veteriner.Hizmetler.Add(new VeterinerHizmet { HizmetId = hizmet.Id });
        }

        foreach (var saat in saatler)
        {
            veteriner.Musaitlikler.Add(new Musaitlik
            {
                Gun = saat.Gun,
                Baslangic = saat.Baslangic,
                Bitis = saat.Bitis
            });
        }

        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
    }
}
