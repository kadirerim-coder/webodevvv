using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class VeterinerServisi : IVeterinerServisi
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<UygulamaKullanicisi> _kullanicilar;

    public VeterinerServisi(UygulamaDbContext db, UserManager<UygulamaKullanicisi> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public async Task<IReadOnlyList<Veteriner>> ListeleAsync(bool sadeceAktif = false)
    {
        return await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .Where(v => !sadeceAktif || v.Aktif)
            .OrderBy(v => v.Kullanici.AdSoyad)
            .ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id)
    {
        return _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public VeterinerFormViewModel FormaCevir(Veteriner veteriner)
    {
        return new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.Kullanici.AdSoyad,
            Eposta = veteriner.Kullanici.Email ?? string.Empty,
            Telefon = veteriner.Kullanici.PhoneNumber,
            Unvan = veteriner.Unvan,
            UzmanlikAlanlari = veteriner.UzmanlikAlanlari,
            Biyografi = veteriner.Biyografi,
            Aktif = veteriner.Aktif,
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.HizmetId).ToList(),
            Musaitlikler = GunAdlari.Sirali.Select(gun =>
            {
                var kayit = veteriner.Musaitlikler.FirstOrDefault(m => m.Gun == gun);
                return new MusaitlikSatiri
                {
                    Gun = gun,
                    Calisiyor = kayit is not null,
                    Baslangic = kayit?.Baslangic ?? new TimeOnly(9, 0),
                    Bitis = kayit?.Bitis ?? new TimeOnly(17, 0)
                };
            }).ToList()
        };
    }

    public async Task<IslemSonucu> OlusturAsync(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            return IslemSonucu.Hata("Şifre zorunludur.");

        var dogrulama = await DogrulaAsync(model, null);
        if (!dogrulama.Basarili)
            return dogrulama;

        var klinik = await _db.Klinikler.FirstAsync();
        var eposta = model.Eposta.Trim();

        await using var islem = await _db.Database.BeginTransactionAsync();
        var kullanici = new UygulamaKullanicisi
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = TemizTelefon(model.Telefon)
        };

        var olusturma = await _kullanicilar.CreateAsync(kullanici, model.Sifre);
        if (!olusturma.Succeeded)
            return KimlikHatasi(olusturma);

        var rol = await _kullanicilar.AddToRoleAsync(kullanici, Rol.Veteriner);
        if (!rol.Succeeded)
            return KimlikHatasi(rol);

        var veteriner = new Veteriner
        {
            KlinikId = klinik.Id,
            KullaniciId = kullanici.Id,
            Unvan = model.Unvan.Trim(),
            UzmanlikAlanlari = model.UzmanlikAlanlari.Trim(),
            Biyografi = model.Biyografi.Trim(),
            Aktif = model.Aktif
        };

        foreach (var hizmetId in model.HizmetIdleri.Distinct())
            veteriner.Hizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });

        foreach (var satir in model.Musaitlikler.Where(s => s.Calisiyor))
        {
            veteriner.Musaitlikler.Add(new Musaitlik
            {
                Gun = satir.Gun,
                Baslangic = satir.Baslangic,
                Bitis = satir.Bitis
            });
        }

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam("Veteriner hekim eklendi.");
    }

    public async Task<IslemSonucu> GuncelleAsync(VeterinerFormViewModel model)
    {
        if (model.Id is null)
            return IslemSonucu.Hata("Hekim bulunamadı.");

        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == model.Id);
        if (veteriner is null)
            return IslemSonucu.Hata("Hekim bulunamadı.");

        var dogrulama = await DogrulaAsync(model, veteriner.KullaniciId);
        if (!dogrulama.Basarili)
            return dogrulama;

        await using var islem = await _db.Database.BeginTransactionAsync();
        var kullanici = veteriner.Kullanici;
        kullanici.AdSoyad = model.AdSoyad.Trim();
        kullanici.PhoneNumber = TemizTelefon(model.Telefon);
        kullanici.Email = model.Eposta.Trim();
        kullanici.UserName = model.Eposta.Trim();

        var guncelleme = await _kullanicilar.UpdateAsync(kullanici);
        if (!guncelleme.Succeeded)
            return KimlikHatasi(guncelleme);

        if (!string.IsNullOrWhiteSpace(model.Sifre))
        {
            var jeton = await _kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
            var sifre = await _kullanicilar.ResetPasswordAsync(kullanici, jeton, model.Sifre);
            if (!sifre.Succeeded)
                return KimlikHatasi(sifre);
        }

        veteriner.Unvan = model.Unvan.Trim();
        veteriner.UzmanlikAlanlari = model.UzmanlikAlanlari.Trim();
        veteriner.Biyografi = model.Biyografi.Trim();
        veteriner.Aktif = model.Aktif;

        _db.VeterinerHizmetler.RemoveRange(veteriner.Hizmetler);
        _db.Musaitlikler.RemoveRange(veteriner.Musaitlikler);
        await _db.SaveChangesAsync();

        foreach (var hizmetId in model.HizmetIdleri.Distinct())
        {
            _db.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veteriner.Id,
                HizmetId = hizmetId
            });
        }

        foreach (var satir in model.Musaitlikler.Where(s => s.Calisiyor))
        {
            _db.Musaitlikler.Add(new Musaitlik
            {
                VeterinerId = veteriner.Id,
                Gun = satir.Gun,
                Baslangic = satir.Baslangic,
                Bitis = satir.Bitis
            });
        }

        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam("Veteriner hekim güncellendi.");
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return IslemSonucu.Hata("Bu hekime ait randevu bulunduğu için kayıt silinemez.");

        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return IslemSonucu.Hata("Hekim bulunamadı.");

        var silme = await _kullanicilar.DeleteAsync(veteriner.Kullanici);
        if (!silme.Succeeded)
            return KimlikHatasi(silme);

        return IslemSonucu.Tamam("Veteriner hekim silindi.");
    }

    private async Task<IslemSonucu> DogrulaAsync(VeterinerFormViewModel model, string? mevcutKullaniciId)
    {
        if (model.HizmetIdleri is not { Count: > 0 })
            return IslemSonucu.Hata("Hekim en az bir hizmet vermelidir.");

        var istenen = model.HizmetIdleri.Distinct().ToList();
        var bulunan = await _db.Hizmetler.CountAsync(h => istenen.Contains(h.Id));
        if (bulunan != istenen.Count)
            return IslemSonucu.Hata("Seçilen hizmetlerden biri bulunamadı.");

        var eposta = model.Eposta.Trim();
        var baska = await _kullanicilar.FindByEmailAsync(eposta);
        if (baska is not null && baska.Id != mevcutKullaniciId)
            return IslemSonucu.Hata("Bu e-posta adresi başka bir hesapta kayıtlı.");

        if (!string.IsNullOrWhiteSpace(model.Sifre) && model.Sifre.Length < 3)
            return IslemSonucu.Hata("Şifre en az 3 karakter olmalıdır.");

        return await MusaitlikDogrulaAsync(model.Musaitlikler);
    }

    private async Task<IslemSonucu> MusaitlikDogrulaAsync(IReadOnlyList<MusaitlikSatiri> satirlar)
    {
        if (satirlar.Count == 0 || satirlar.Select(s => s.Gun).Distinct().Count() != satirlar.Count)
            return IslemSonucu.Hata("Müsaitlik günleri eksik veya tekrarlı gönderildi.");

        if (!satirlar.Any(s => s.Calisiyor))
            return IslemSonucu.Hata("Hekim en az bir gün müsait olmalıdır.");

        var klinik = await _db.Klinikler.Include(k => k.CalismaSaatleri).FirstAsync();
        foreach (var satir in satirlar.Where(s => s.Calisiyor))
        {
            if (satir.Baslangic >= satir.Bitis)
                return IslemSonucu.Hata($"{GunAdlari.Yazi(satir.Gun)} için başlangıç saati bitişten önce olmalıdır.");

            var klinikGunu = klinik.CalismaSaatleri.FirstOrDefault(s => s.Gun == satir.Gun);
            if (klinikGunu is null || klinikGunu.Kapali)
                return IslemSonucu.Hata($"{GunAdlari.Yazi(satir.Gun)} günü klinik kapalı. Hekim bu gün için müsait olamaz.");

            if (satir.Baslangic < klinikGunu.Acilis || satir.Bitis > klinikGunu.Kapanis)
            {
                return IslemSonucu.Hata(
                    $"{GunAdlari.Yazi(satir.Gun)} için hekim saatleri klinik aralığının ({klinikGunu.Acilis:HH:mm}-{klinikGunu.Kapanis:HH:mm}) içinde olmalıdır.");
            }
        }

        return IslemSonucu.Tamam("Müsaitlik uygun.");
    }

    private static string? TemizTelefon(string? telefon)
        => string.IsNullOrWhiteSpace(telefon) ? null : telefon.Trim();

    private static IslemSonucu KimlikHatasi(IdentityResult sonuc)
        => IslemSonucu.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
}
