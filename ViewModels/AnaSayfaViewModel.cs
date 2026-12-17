using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; init; }

    public IReadOnlyList<Hizmet> Hizmetler { get; init; } = [];

    public IReadOnlyList<Veteriner> Veterinerler { get; init; } = [];
}
