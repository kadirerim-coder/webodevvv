using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public interface IHayvanServisi
{
    Task<IReadOnlyList<EvcilHayvan>> ListeleAsync(KullaniciBaglami kim);

    Task<EvcilHayvan?> GetirAsync(int id, KullaniciBaglami kim);

    Task<IslemSonucu> EkleAsync(KullaniciBaglami kim, string ad, string tur, string irk, DateOnly dogum, decimal kilo, string? fotografYolu);

    Task<IslemSonucu> GuncelleAsync(KullaniciBaglami kim, int id, string ad, string tur, string irk, DateOnly dogum, decimal kilo, string? fotografYolu);

    Task<IslemSonucu> SilAsync(KullaniciBaglami kim, int id);

    Task<AsiKaydi?> AsiGetirAsync(int id, KullaniciBaglami kim);

    Task<IslemSonucu> AsiKaydetAsync(KullaniciBaglami kim, int? id, int hayvanId, string asiAdi, DateOnly uygulama, DateOnly sonraki, string? notMetni);

    Task<IslemSonucu> AsiSilAsync(KullaniciBaglami kim, int id);

    Task<IReadOnlyList<AsiTakvimDto>> AsiTakvimiAsync(KullaniciBaglami kim, string hayvanAdi);

    Task<AsiTakvimDto?> AsiTakvimiAsync(KullaniciBaglami kim, int hayvanId);
}
