using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VetKlinik.ViewModels;

public class HayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40, ErrorMessage = "Tür en fazla 40 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Range(typeof(decimal), "0.1", "200", ErrorMessage = "Kilo 0,1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo")]
    public decimal Kilo { get; set; } = 5;

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    public string? MevcutFotograf { get; set; }
}
