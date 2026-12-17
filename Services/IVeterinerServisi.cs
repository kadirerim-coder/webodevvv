using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IVeterinerServisi
{
    Task<IReadOnlyList<Veteriner>> ListeleAsync(bool sadeceAktif = false);

    Task<Veteriner?> GetirAsync(int id);

    VeterinerFormViewModel FormaCevir(Veteriner veteriner);

    Task<IslemSonucu> OlusturAsync(VeterinerFormViewModel model);

    Task<IslemSonucu> GuncelleAsync(VeterinerFormViewModel model);

    Task<IslemSonucu> SilAsync(int id);
}
