using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hizmet adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(400, ErrorMessage = "Açıklama en fazla 400 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = string.Empty;

    [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<VeterinerHizmet> Veterinerler { get; set; } = new List<VeterinerHizmet>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
