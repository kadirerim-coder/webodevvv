using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VeterinerSayfaViewModel
{
    public VeterinerFormViewModel Form { get; set; } = new();

    public IReadOnlyList<Hizmet> Hizmetler { get; set; } = [];
}
