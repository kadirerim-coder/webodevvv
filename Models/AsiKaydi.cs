namespace VetKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly UygulamaTarihi { get; set; }

    public DateOnly SonrakiDozTarihi { get; set; }

    public string? NotMetni { get; set; }
}
