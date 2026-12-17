namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = string.Empty;

    public UygulamaKullanicisi Sahip { get; set; } = null!;

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateOnly DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
