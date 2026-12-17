using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class MusaitlikSatiri
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Çalışıyor")]
    public bool Calisiyor { get; set; }

    public TimeOnly Baslangic { get; set; }

    public TimeOnly Bitis { get; set; }

    public static List<MusaitlikSatiri> BosHafta()
    {
        return GunAdlari.Sirali.Select(gun => new MusaitlikSatiri
        {
            Gun = gun,
            Calisiyor = gun is >= DayOfWeek.Monday and <= DayOfWeek.Friday,
            Baslangic = new TimeOnly(9, 0),
            Bitis = new TimeOnly(17, 0)
        }).ToList();
    }
}
