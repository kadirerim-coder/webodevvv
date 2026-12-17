using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Telefon { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Eposta { get; set; } = string.Empty;

    [Required]
    [StringLength(600)]
    public string Aciklama { get; set; } = string.Empty;

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; } = new List<KlinikCalismaSaati>();

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
