using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

public class UygulamaKullanicisi : IdentityUser
{
    [Required]
    [StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    public Veteriner? Veteriner { get; set; }

    public ICollection<EvcilHayvan> Hayvanlar { get; set; } = new List<EvcilHayvan>();
}
