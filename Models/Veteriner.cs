namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    public string KullaniciId { get; set; } = string.Empty;

    public UygulamaKullanicisi Kullanici { get; set; } = null!;

    public string Unvan { get; set; } = string.Empty;

    public string UzmanlikAlanlari { get; set; } = string.Empty;

    public string Biyografi { get; set; } = string.Empty;

    public bool Aktif { get; set; } = true;

    public ICollection<VeterinerHizmet> Hizmetler { get; set; } = new List<VeterinerHizmet>();

    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
