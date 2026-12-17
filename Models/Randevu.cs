namespace VetKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public DateTime Baslangic { get; set; }

    public DateTime Bitis { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    public string? KararNotu { get; set; }

    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
}
