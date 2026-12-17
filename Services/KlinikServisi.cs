using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class KlinikServisi : IKlinikServisi
{
    private readonly UygulamaDbContext _db;

    public KlinikServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public Task<Klinik?> GetirAsync()
    {
        return _db.Klinikler
            .AsNoTracking()
            .Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync();
    }

    public KlinikFormViewModel FormaCevir(Klinik klinik)
    {
        return new KlinikFormViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            Eposta = klinik.Eposta,
            Aciklama = klinik.Aciklama,
            Saatler = GunAdlari.Sirali.Select(gun =>
            {
                var kayit = klinik.CalismaSaatleri.FirstOrDefault(s => s.Gun == gun);
                return new CalismaSaatiSatiri
                {
                    Gun = gun,
                    Kapali = kayit?.Kapali ?? false,
                    Acilis = kayit?.Acilis ?? new TimeOnly(9, 0),
                    Kapanis = kayit?.Kapanis ?? new TimeOnly(19, 0)
                };
            }).ToList()
        };
    }

    public async Task<IslemSonucu> GuncelleAsync(KlinikFormViewModel model)
    {
        if (model.Saatler.Count != 7 || model.Saatler.Select(s => s.Gun).Distinct().Count() != 7)
            return IslemSonucu.Hata("Haftanın her günü için bir çalışma satırı gönderilmelidir.");

        foreach (var satir in model.Saatler.Where(s => !s.Kapali))
        {
            if (satir.Acilis >= satir.Kapanis)
                return IslemSonucu.Hata($"{GunAdlari.Yazi(satir.Gun)} için açılış saati kapanıştan önce olmalıdır.");
        }

        var klinik = await _db.Klinikler
            .Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync(k => k.Id == model.Id);
        if (klinik is null)
            return IslemSonucu.Hata("Klinik bulunamadı.");

        var veterinerler = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Musaitlikler)
            .ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            foreach (var musaitlik in veteriner.Musaitlikler)
            {
                var gun = model.Saatler.First(s => s.Gun == musaitlik.Gun);
                if (gun.Kapali || musaitlik.Baslangic < gun.Acilis || musaitlik.Bitis > gun.Kapanis)
                {
                    return IslemSonucu.Hata(
                        $"{veteriner.Kullanici.AdSoyad}, {GunAdlari.Yazi(musaitlik.Gun)} günü yeni klinik saatlerinin dışında kalıyor. Önce hekim müsaitliğini güncelleyin.");
                }
            }
        }

        await using var islem = await _db.Database.BeginTransactionAsync();
        _db.KlinikCalismaSaatleri.RemoveRange(klinik.CalismaSaatleri);
        await _db.SaveChangesAsync();

        foreach (var satir in model.Saatler)
        {
            _db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
            {
                KlinikId = klinik.Id,
                Gun = satir.Gun,
                Kapali = satir.Kapali,
                Acilis = satir.Acilis,
                Kapanis = satir.Kapanis
            });
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.Eposta = model.Eposta.Trim();
        klinik.Aciklama = model.Aciklama.Trim();
        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam("Klinik bilgileri güncellendi.");
    }
}
