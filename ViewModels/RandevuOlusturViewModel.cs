using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class RandevuOlusturViewModel
{
    public int EvcilHayvanId { get; set; }

    public int HizmetId { get; set; }

    public int VeterinerId { get; set; }

    public string? Baslangic { get; set; }

    public string? Tarih { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = [];

    public List<Hizmet> Hizmetler { get; set; } = [];
}
