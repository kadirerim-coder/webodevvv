using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class KlinikFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Klinik adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [StringLength(120)]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tanıtım metni zorunludur.")]
    [StringLength(600, ErrorMessage = "Tanıtım en fazla 600 karakter olabilir.")]
    [Display(Name = "Tanıtım")]
    public string Aciklama { get; set; } = string.Empty;

    public List<CalismaSaatiSatiri> Saatler { get; set; } = [];
}
