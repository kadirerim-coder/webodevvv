using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public class RandevuServisi : IRandevuServisi
{
    private static readonly RandevuDurumu[] DoluDurumlar =
    [
        RandevuDurumu.Bekliyor,
        RandevuDurumu.Onaylandi,
        RandevuDurumu.Tamamlandi
    ];

    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VeterinerOzetDto>> HekimleriListeleAsync()
    {
        var kayitlar = await _db.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.Kullanici.AdSoyad)
            .Select(v => new
            {
                v.Id,
                v.Kullanici.AdSoyad,
                v.Unvan,
                v.UzmanlikAlanlari,
                v.Aktif,
                Hizmetler = v.Hizmetler.Select(h => h.Hizmet.Ad).ToList()
            })
            .ToListAsync();

        return kayitlar
            .Select(v => new VeterinerOzetDto(v.Id, v.AdSoyad, v.Unvan, v.UzmanlikAlanlari, v.Aktif, v.Hizmetler.OrderBy(a => a).ToList()))
            .ToList();
    }

    public async Task<SaatSorguSonucu> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return SaatSorguSonucu.Hata("Geçmiş bir gün için saat seçilemez.");

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
            return SaatSorguSonucu.Yok("Hizmet bulunamadı.");
        if (!hizmet.Aktif)
            return SaatSorguSonucu.Hata("Bu hizmet şu an randevuya kapalı.");

        var hekimler = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Musaitlikler)
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.HizmetId == hizmetId))
            .OrderBy(v => v.Kullanici.AdSoyad)
            .ToListAsync();

        var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSon = gunBas.AddDays(1);
        var dolu = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Baslangic < gunSon && r.Bitis > gunBas && DoluDurumlar.Contains(r.Durum))
            .Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis })
            .ToListAsync();

        var simdi = DateTime.Now;
        var liste = new List<UygunSaatDto>();
        foreach (var hekim in hekimler)
        {
            var musait = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == tarih.DayOfWeek);
            if (musait is null)
                continue;

            var ad = hekim.Kullanici.AdSoyad;
            for (var saat = musait.Baslangic; ; saat = saat.AddMinutes(15))
            {
                if (saat < musait.Baslangic)
                    break;

                var bitisAraligi = saat.ToTimeSpan() + TimeSpan.FromMinutes(hizmet.SureDakika);
                if (bitisAraligi > musait.Bitis.ToTimeSpan())
                    break;

                var slotBas = tarih.ToDateTime(saat);
                var slotBit = slotBas.AddMinutes(hizmet.SureDakika);
                if (slotBas <= simdi)
                    continue;
                if (dolu.Any(r => r.VeterinerId == hekim.Id && r.Baslangic < slotBit && r.Bitis > slotBas))
                    continue;

                liste.Add(new UygunSaatDto(hekim.Id, ad, slotBas.ToString("yyyy-MM-ddTHH:mm"), slotBit.ToString("HH:mm")));
            }
        }

        return SaatSorguSonucu.Tamam(hizmet.Ad, liste);
    }

    public async Task<IReadOnlyList<HizmetRaporDto>> HizmetRaporuAsync()
    {
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        var gruplar = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
            .GroupBy(r => r.HizmetId)
            .Select(g => new
            {
                HizmetId = g.Key,
                Sayi = g.Count(),
                Ciro = g.Sum(x => x.Durum == RandevuDurumu.Bekliyor ? 0m : x.Ucret)
            })
            .ToListAsync();

        return hizmetler
            .Select(h =>
            {
                var grup = gruplar.FirstOrDefault(g => g.HizmetId == h.Id);
                return new HizmetRaporDto(h.Id, h.Ad, grup?.Sayi ?? 0, grup?.Ciro ?? 0m);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<Randevu>> ListeleAsync(KullaniciBaglami kim)
    {
        var sorgu = Detayli().AsQueryable();
        sorgu = YetkiyeGore(sorgu, kim);
        return await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, KullaniciBaglami kim)
    {
        var kayit = await Detayli().FirstOrDefaultAsync(r => r.Id == id);
        if (kayit is null || !Gorebilir(kayit, kim))
            return null;
        return kayit;
    }

    public async Task<RandevuDto?> GetirDtoAsync(int id, KullaniciBaglami kim)
    {
        var kayit = await GetirAsync(id, kim);
        return kayit is null ? null : Donustur(kayit);
    }

    public async Task<IslemSonucu> OlusturAsync(KullaniciBaglami kim, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        if (!kim.Uye)
            return IslemSonucu.Hata("Randevuyu hayvan sahibi oluşturabilir.");

        baslangic = DateTime.SpecifyKind(baslangic, DateTimeKind.Unspecified);
        if (baslangic <= DateTime.Now)
            return IslemSonucu.Hata("Geçmiş bir saate randevu alınamaz.");

        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kim.Id);
        if (hayvan is null)
            return IslemSonucu.Hata("Hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
            return IslemSonucu.Hata("Hizmet bulunamadı.");

        var veteriner = await _db.Veterinerler.Include(v => v.Musaitlikler).FirstOrDefaultAsync(v => v.Id == veterinerId && v.Aktif);
        if (veteriner is null)
            return IslemSonucu.Hata("Hekim bulunamadı.");

        if (!await _db.VeterinerHizmetler.AnyAsync(x => x.VeterinerId == veterinerId && x.HizmetId == hizmetId))
            return IslemSonucu.Hata("Seçilen hekim bu hizmeti vermiyor.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return IslemSonucu.Hata("Randevu aynı gün içinde bitmelidir.");

        var musait = veteriner.Musaitlikler.FirstOrDefault(m => m.Gun == baslangic.DayOfWeek);
        if (musait is null)
            return IslemSonucu.Hata($"{GunAdlari.Yazi(baslangic.DayOfWeek)} günü bu hekim çalışmıyor.");

        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        if (basSaat < musait.Baslangic || bitSaat > musait.Bitis)
            return IslemSonucu.Hata("Seçilen saat hekimin müsaitlik aralığına sığmıyor. Hizmet süresi de hesaba katıldı.");

        await using var islem = await _db.Database.BeginTransactionAsync();
        if (await CakismaVarMiAsync(veterinerId, baslangic, bitis))
            return IslemSonucu.Hata("Bu saat başka bir randevuyla çakışıyor. Hizmet süresi de hesaba katıldı.");

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = veteriner.Id,
            Baslangic = baslangic,
            Bitis = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam("Randevu alındı. Onay bekliyor.", randevu.Id);
    }

    public async Task<IslemSonucu> KararVerAsync(KullaniciBaglami kim, int id, bool onay, string? notu)
    {
        var kayit = await _db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
        if (kayit is null || !await GorebilirKayitAsync(kayit, kim))
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (!kim.Admin && kayit.Veteriner.KullaniciId != kim.Id)
            return IslemSonucu.Hata("Bu randevuya karar veremezsiniz.");
        if (kayit.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Hata("Yalnızca bekleyen randevuya karar verilebilir.");
        if (notu is not null && notu.Trim().Length > 400)
            return IslemSonucu.Hata("Karar notu en fazla 400 karakter olabilir.");

        kayit.Durum = onay ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi;
        kayit.KararNotu = string.IsNullOrWhiteSpace(notu) ? null : notu.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(onay ? "Randevu onaylandı." : "Randevu reddedildi.", kayit.Id);
    }

    public async Task<IslemSonucu> MuayeneNotuAsync(KullaniciBaglami kim, int id, string notu)
    {
        var kayit = await _db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
        if (kayit is null || !await GorebilirKayitAsync(kayit, kim))
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (!kim.Admin && kayit.Veteriner.KullaniciId != kim.Id)
            return IslemSonucu.Hata("Bu randevuya muayene notu yazamazsınız.");
        if (kayit.Durum != RandevuDurumu.Onaylandi && kayit.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Hata("Muayene notu, onaylanmış randevuya yazılır.");
        if (string.IsNullOrWhiteSpace(notu) || notu.Trim().Length > 1000)
            return IslemSonucu.Hata("Muayene notu zorunludur ve en fazla 1000 karakter olabilir.");

        kayit.MuayeneNotu = notu.Trim();
        kayit.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Muayene notu kaydedildi.", kayit.Id);
    }

    public async Task<IslemSonucu> IptalAsync(KullaniciBaglami kim, int id)
    {
        var kayit = await _db.Randevular.Include(r => r.EvcilHayvan).FirstOrDefaultAsync(r => r.Id == id);
        if (kayit is null || !await GorebilirKayitAsync(kayit, kim))
            return IslemSonucu.Hata("Randevu bulunamadı.");
        if (kayit.EvcilHayvan.SahipId != kim.Id)
            return IslemSonucu.Hata("Randevuyu hayvan sahibi iptal edebilir.");
        if (kayit.Durum != RandevuDurumu.Bekliyor && kayit.Durum != RandevuDurumu.Onaylandi)
            return IslemSonucu.Hata("Bu randevu iptal edilemez.");

        kayit.Durum = RandevuDurumu.Iptal;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu iptal edildi.", kayit.Id);
    }

    public async Task<IslemSonucu> SilAsync(KullaniciBaglami kim, int id)
    {
        var kayit = await _db.Randevular.Include(r => r.EvcilHayvan).FirstOrDefaultAsync(r => r.Id == id);
        if (kayit is null || !await GorebilirKayitAsync(kayit, kim))
            return IslemSonucu.Hata("Randevu bulunamadı.");

        var sahibi = kayit.EvcilHayvan.SahipId == kim.Id;
        var silinebilir = kim.Admin || (sahibi && kayit.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Reddedildi or RandevuDurumu.Iptal);
        if (!silinebilir)
            return IslemSonucu.Hata("Onaylı veya tamamlanmış randevu silinemez. Önce iptal edilebilir.");

        _db.Randevular.Remove(kayit);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu silindi.");
    }

    public Task<int> SayAsync(RandevuDurumu durum) => _db.Randevular.CountAsync(r => r.Durum == durum);

    private IQueryable<Randevu> Detayli() =>
        _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
                .ThenInclude(v => v.Kullanici);

    private static IQueryable<Randevu> YetkiyeGore(IQueryable<Randevu> sorgu, KullaniciBaglami kim)
    {
        if (kim.Admin)
            return sorgu;
        if (kim.Veteriner && kim.Uye)
            return sorgu.Where(r => r.Veteriner.KullaniciId == kim.Id || r.EvcilHayvan.SahipId == kim.Id);
        if (kim.Veteriner)
            return sorgu.Where(r => r.Veteriner.KullaniciId == kim.Id);
        return sorgu.Where(r => r.EvcilHayvan.SahipId == kim.Id);
    }

    private static bool Gorebilir(Randevu kayit, KullaniciBaglami kim)
    {
        if (kim.Admin)
            return true;
        if (kim.Veteriner && kayit.Veteriner.KullaniciId == kim.Id)
            return true;
        return kayit.EvcilHayvan.SahipId == kim.Id;
    }

    private async Task<bool> GorebilirKayitAsync(Randevu kayit, KullaniciBaglami kim)
    {
        if (kim.Admin)
            return true;
        if (kayit.EvcilHayvan is not null && kayit.EvcilHayvan.SahipId == kim.Id)
            return true;
        if (kayit.Veteriner is not null && kim.Veteriner && kayit.Veteriner.KullaniciId == kim.Id)
            return true;

        return await _db.Randevular.AnyAsync(r =>
            r.Id == kayit.Id &&
            (r.EvcilHayvan.SahipId == kim.Id || (kim.Veteriner && r.Veteriner.KullaniciId == kim.Id)));
    }

    private Task<bool> CakismaVarMiAsync(int veterinerId, DateTime baslangic, DateTime bitis) =>
        _db.Randevular.AnyAsync(r =>
            r.VeterinerId == veterinerId &&
            DoluDurumlar.Contains(r.Durum) &&
            r.Baslangic < bitis &&
            r.Bitis > baslangic);

    private static RandevuDto Donustur(Randevu r) => new(
        r.Id,
        r.EvcilHayvan.Ad,
        r.EvcilHayvan.Sahip.AdSoyad,
        r.Hizmet.Ad,
        r.Veteriner.Kullanici.AdSoyad,
        r.Baslangic.ToString("yyyy-MM-ddTHH:mm"),
        r.Bitis.ToString("HH:mm"),
        r.SureDakika,
        r.Ucret,
        RandevuDurumYazi.Yaz(r.Durum),
        r.KararNotu,
        r.MuayeneNotu);
}
