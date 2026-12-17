namespace VetKlinik.Models;

public class KlinikCalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    public DayOfWeek Gun { get; set; }

    public bool Kapali { get; set; }

    public TimeOnly Acilis { get; set; }

    public TimeOnly Kapanis { get; set; }
}
