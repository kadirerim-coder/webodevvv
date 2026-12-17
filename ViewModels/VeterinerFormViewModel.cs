using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class VeterinerFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [StringLength(120)]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(80, ErrorMessage = "Unvan en fazla 80 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(200, ErrorMessage = "Uzmanlık alanları en fazla 200 karakter olabilir.")]
    [Display(Name = "Uzmanlık alanları")]
    public string UzmanlikAlanlari { get; set; } = string.Empty;

    [Required(ErrorMessage = "Biyografi zorunludur.")]
    [StringLength(600, ErrorMessage = "Biyografi en fazla 600 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string Biyografi { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    public List<int> HizmetIdleri { get; set; } = [];

    public List<MusaitlikSatiri> Musaitlikler { get; set; } = [];
}
