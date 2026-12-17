using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class CalismaSaatiSatiri
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Kapalı")]
    public bool Kapali { get; set; }

    public TimeOnly Acilis { get; set; }

    public TimeOnly Kapanis { get; set; }
}
