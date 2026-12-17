using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IKlinikServisi
{
    Task<Klinik?> GetirAsync();

    KlinikFormViewModel FormaCevir(Klinik klinik);

    Task<IslemSonucu> GuncelleAsync(KlinikFormViewModel model);
}
