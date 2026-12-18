using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public interface IRandevuServisi
{
    Task<IReadOnlyList<VeterinerOzetDto>> HekimleriListeleAsync();

    Task<SaatSorguSonucu> UygunSaatlerAsync(int hizmetId, DateOnly tarih);

    Task<IReadOnlyList<HizmetRaporDto>> HizmetRaporuAsync();

    Task<IReadOnlyList<Randevu>> ListeleAsync(KullaniciBaglami kim);

    Task<Randevu?> GetirAsync(int id, KullaniciBaglami kim);

    Task<RandevuDto?> GetirDtoAsync(int id, KullaniciBaglami kim);

    Task<IslemSonucu> OlusturAsync(KullaniciBaglami kim, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic);

    Task<IslemSonucu> KararVerAsync(KullaniciBaglami kim, int id, bool onay, string? notu);

    Task<IslemSonucu> MuayeneNotuAsync(KullaniciBaglami kim, int id, string notu);

    Task<IslemSonucu> IptalAsync(KullaniciBaglami kim, int id);

    Task<IslemSonucu> SilAsync(KullaniciBaglami kim, int id);

    Task<int> SayAsync(RandevuDurumu durum);
}
