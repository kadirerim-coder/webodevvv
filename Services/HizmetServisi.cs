using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class HizmetServisi : IHizmetServisi
{
    private readonly UygulamaDbContext _db;

    public HizmetServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Hizmet>> ListeleAsync(bool sadeceAktif = false)
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .Where(h => !sadeceAktif || h.Aktif)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public Task<Hizmet?> GetirAsync(int id)
    {
        return _db.Hizmetler
            .AsNoTracking()
            .Include(h => h.Veterinerler)
                .ThenInclude(vh => vh.Veteriner)
                    .ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Hizmet hizmet)
    {
        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
            return IslemSonucu.Hata("Önce klinik kaydı oluşturulmalıdır.");

        hizmet.Ad = hizmet.Ad.Trim();
        hizmet.Aciklama = hizmet.Aciklama.Trim();
        hizmet.KlinikId = klinik.Id;

        if (await AdVarMiAsync(hizmet.Ad, 0))
            return IslemSonucu.Hata("Bu isimde bir hizmet zaten var.");

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hizmet eklendi.");
    }

    public async Task<IslemSonucu> GuncelleAsync(Hizmet gelen)
    {
        var kayit = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == gelen.Id);
        if (kayit is null)
            return IslemSonucu.Hata("Hizmet bulunamadı.");

        var ad = gelen.Ad.Trim();
        if (await AdVarMiAsync(ad, kayit.Id))
            return IslemSonucu.Hata("Bu isimde bir hizmet zaten var.");

        kayit.Ad = ad;
        kayit.Aciklama = gelen.Aciklama.Trim();
        kayit.SureDakika = gelen.SureDakika;
        kayit.Ucret = gelen.Ucret;
        kayit.Aktif = gelen.Aktif;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hizmet güncellendi.");
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var kayit = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (kayit is null)
            return IslemSonucu.Hata("Hizmet bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            return IslemSonucu.Hata("Bu hizmete bağlı randevu olduğu için silinemez. Hizmeti pasif yapabilirsiniz.");

        _db.Hizmetler.Remove(kayit);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hizmet silindi.");
    }

    private async Task<bool> AdVarMiAsync(string ad, int haricId)
    {
        var adlar = await _db.Hizmetler
            .Where(h => h.Id != haricId)
            .Select(h => h.Ad)
            .ToListAsync();
        return adlar.Any(a => string.Equals(a, ad, StringComparison.CurrentCultureIgnoreCase));
    }
}
