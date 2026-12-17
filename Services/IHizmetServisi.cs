using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IHizmetServisi
{
    Task<IReadOnlyList<Hizmet>> ListeleAsync(bool sadeceAktif = false);

    Task<Hizmet?> GetirAsync(int id);

    Task<IslemSonucu> EkleAsync(Hizmet hizmet);

    Task<IslemSonucu> GuncelleAsync(Hizmet hizmet);

    Task<IslemSonucu> SilAsync(int id);
}
