using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class AsiFormViewModel
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Aşı adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Uygulama tarihi")]
    public DateOnly UygulamaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly SonrakiDozTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(1));

    [StringLength(400, ErrorMessage = "Not en fazla 400 karakter olabilir.")]
    [Display(Name = "Not")]
    public string? NotMetni { get; set; }
}
