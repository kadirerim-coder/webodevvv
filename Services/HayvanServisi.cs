using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public class HayvanServisi : IHayvanServisi
{
    private readonly UygulamaDbContext _db;

    public HayvanServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EvcilHayvan>> ListeleAsync(KullaniciBaglami kim)
    {
        var sorgu = _db.EvcilHayvanlar.AsNoTracking().Include(h => h.Sahip).AsQueryable();
        sorgu = YetkiyeGore(sorgu, kim);
        return await sorgu.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<EvcilHayvan?> GetirAsync(int id, KullaniciBaglami kim)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
                    .ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan is null || !await GorebilirMiAsync(hayvan.Id, hayvan.SahipId, kim))
            return null;

        return hayvan;
    }

    public async Task<IslemSonucu> EkleAsync(KullaniciBaglami kim, string ad, string tur, string irk, DateOnly dogum, decimal kilo, string? fotografYolu)
    {
        if (!kim.Uye)
            return IslemSonucu.Hata("Hayvan kaydını hayvan sahibi oluşturabilir.");

        var kontrol = BilgiKontrol(ad, tur, irk, dogum, kilo);
        if (kontrol is not null)
            return IslemSonucu.Hata(kontrol);

        var hayvan = new EvcilHayvan
        {
            SahipId = kim.Id,
            Ad = ad.Trim(),
            Tur = tur.Trim(),
            Irk = irk.Trim(),
            DogumTarihi = dogum,
            Kilo = kilo,
            FotografYolu = fotografYolu
        };
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hayvan kaydı oluşturuldu.", hayvan.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(KullaniciBaglami kim, int id, string ad, string tur, string irk, DateOnly dogum, decimal kilo, string? fotografYolu)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null || !Yazabilir(hayvan.SahipId, kim))
            return IslemSonucu.Hata("Hayvan bulunamadı.");

        var kontrol = BilgiKontrol(ad, tur, irk, dogum, kilo);
        if (kontrol is not null)
            return IslemSonucu.Hata(kontrol);

        hayvan.Ad = ad.Trim();
        hayvan.Tur = tur.Trim();
        hayvan.Irk = irk.Trim();
        hayvan.DogumTarihi = dogum;
        hayvan.Kilo = kilo;
        hayvan.FotografYolu = fotografYolu;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hayvan kaydı güncellendi.", hayvan.Id);
    }

    public async Task<IslemSonucu> SilAsync(KullaniciBaglami kim, int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null || !Yazabilir(hayvan.SahipId, kim))
            return IslemSonucu.Hata("Hayvan bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return IslemSonucu.Hata("Bu hayvana bağlı randevu olduğu için kayıt silinemez.");

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Hayvan kaydı silindi.");
    }

    public async Task<AsiKaydi?> AsiGetirAsync(int id, KullaniciBaglami kim)
    {
        var kayit = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null || !await GorebilirMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan.SahipId, kim))
            return null;

        return kayit;
    }

    public async Task<IslemSonucu> AsiKaydetAsync(KullaniciBaglami kim, int? id, int hayvanId, string asiAdi, DateOnly uygulama, DateOnly sonraki, string? notMetni)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null || !await AsiYazabilirMiAsync(hayvan.Id, hayvan.SahipId, kim))
            return IslemSonucu.Hata("Hayvan bulunamadı.");

        var kontrol = AsiKontrol(asiAdi, uygulama, sonraki, notMetni);
        if (kontrol is not null)
            return IslemSonucu.Hata(kontrol);

        AsiKaydi kayit;
        if (id is null)
        {
            kayit = new AsiKaydi { EvcilHayvanId = hayvan.Id };
            _db.AsiKayitlari.Add(kayit);
        }
        else
        {
            var bulunan = await _db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvanId == hayvan.Id);
            if (bulunan is null)
                return IslemSonucu.Hata("Aşı kaydı bulunamadı.");
            kayit = bulunan;
        }

        kayit.AsiAdi = asiAdi.Trim();
        kayit.UygulamaTarihi = uygulama;
        kayit.SonrakiDozTarihi = sonraki;
        kayit.NotMetni = string.IsNullOrWhiteSpace(notMetni) ? null : notMetni.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(id is null ? "Aşı kaydı eklendi." : "Aşı kaydı güncellendi.", kayit.Id);
    }

    public async Task<IslemSonucu> AsiSilAsync(KullaniciBaglami kim, int id)
    {
        var kayit = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null || !await AsiYazabilirMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan.SahipId, kim))
            return IslemSonucu.Hata("Aşı kaydı bulunamadı.");

        var hayvanId = kayit.EvcilHayvanId;
        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Aşı kaydı silindi.", hayvanId);
    }

    public async Task<IReadOnlyList<AsiTakvimDto>> AsiTakvimiAsync(KullaniciBaglami kim, string hayvanAdi)
    {
        var ad = hayvanAdi.Trim();
        if (ad.Length == 0)
            return [];

        var hayvanlar = await YetkiyeGore(_db.EvcilHayvanlar.AsNoTracking().Include(h => h.AsiKayitlari), kim).ToListAsync();
        return hayvanlar
            .Where(h => string.Equals(h.Ad, ad, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(h => h.Id)
            .Select(Takvim)
            .ToList();
    }

    public async Task<AsiTakvimDto?> AsiTakvimiAsync(KullaniciBaglami kim, int hayvanId)
    {
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking().Include(h => h.AsiKayitlari).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null || !await GorebilirMiAsync(hayvan.Id, hayvan.SahipId, kim))
            return null;
        return Takvim(hayvan);
    }

    private IQueryable<EvcilHayvan> YetkiyeGore(IQueryable<EvcilHayvan> sorgu, KullaniciBaglami kim)
    {
        if (kim.Admin)
            return sorgu;

        if (kim.Veteriner && kim.Uye)
            return sorgu.Where(h => h.SahipId == kim.Id || h.Randevular.Any(r => r.Veteriner.KullaniciId == kim.Id));

        if (kim.Veteriner)
            return sorgu.Where(h => h.Randevular.Any(r => r.Veteriner.KullaniciId == kim.Id));

        return sorgu.Where(h => h.SahipId == kim.Id);
    }

    private async Task<bool> GorebilirMiAsync(int hayvanId, string sahipId, KullaniciBaglami kim)
    {
        if (kim.Admin || sahipId == kim.Id)
            return true;
        if (!kim.Veteriner)
            return false;
        return await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId && r.Veteriner.KullaniciId == kim.Id);
    }

    private static bool Yazabilir(string sahipId, KullaniciBaglami kim) => kim.Admin || sahipId == kim.Id;

    private async Task<bool> AsiYazabilirMiAsync(int hayvanId, string sahipId, KullaniciBaglami kim) =>
        await GorebilirMiAsync(hayvanId, sahipId, kim);

    private static string? BilgiKontrol(string ad, string tur, string irk, DateOnly dogum, decimal kilo)
    {
        if (string.IsNullOrWhiteSpace(ad) || ad.Trim().Length > 80)
            return "Hayvan adı zorunludur ve en fazla 80 karakter olabilir.";
        if (string.IsNullOrWhiteSpace(tur) || tur.Trim().Length > 40)
            return "Tür zorunludur ve en fazla 40 karakter olabilir.";
        if (string.IsNullOrWhiteSpace(irk) || irk.Trim().Length > 80)
            return "Irk zorunludur ve en fazla 80 karakter olabilir.";
        if (dogum > DateOnly.FromDateTime(DateTime.Today) || dogum.Year < 1990)
            return "Doğum tarihi bugünden sonra ya da 1990'dan önce olamaz.";
        if (kilo < 0.1m || kilo > 200m)
            return "Kilo 0,1 ile 200 arasında olmalıdır.";
        return null;
    }

    private static string? AsiKontrol(string asiAdi, DateOnly uygulama, DateOnly sonraki, string? notMetni)
    {
        if (string.IsNullOrWhiteSpace(asiAdi) || asiAdi.Trim().Length > 80)
            return "Aşı adı zorunludur ve en fazla 80 karakter olabilir.";
        if (uygulama > DateOnly.FromDateTime(DateTime.Today))
            return "Uygulama tarihi bugünden sonra olamaz.";
        if (sonraki < uygulama)
            return "Sonraki doz tarihi, uygulama tarihinden önce olamaz.";
        if (notMetni is not null && notMetni.Trim().Length > 400)
            return "Aşı notu en fazla 400 karakter olabilir.";
        return null;
    }

    private static AsiTakvimDto Takvim(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var satirlar = hayvan.AsiKayitlari
            .OrderByDescending(a => a.UygulamaTarihi)
            .Select(a => new AsiSatiriDto(
                a.Id,
                a.AsiAdi,
                a.UygulamaTarihi.ToString("dd.MM.yyyy"),
                a.SonrakiDozTarihi.ToString("dd.MM.yyyy"),
                a.NotMetni))
            .ToList();
        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiSatiriDto(
                a.Id,
                a.AsiAdi,
                a.UygulamaTarihi.ToString("dd.MM.yyyy"),
                a.SonrakiDozTarihi.ToString("dd.MM.yyyy"),
                a.NotMetni))
            .ToList();
        return new AsiTakvimDto(hayvan.Id, hayvan.Ad, hayvan.Tur, satirlar, yaklasan);
    }
}
