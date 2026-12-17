using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Rol.Admin)]
public class YonetimController : Controller
{
    private readonly IKlinikServisi _klinik;
    private readonly IHizmetServisi _hizmetler;
    private readonly IVeterinerServisi _veterinerler;

    public YonetimController(IKlinikServisi klinik, IHizmetServisi hizmetler, IVeterinerServisi veterinerler)
    {
        _klinik = klinik;
        _hizmetler = hizmetler;
        _veterinerler = veterinerler;
    }

    public async Task<IActionResult> Index()
    {
        var klinik = await _klinik.GetirAsync();
        var hizmetler = await _hizmetler.ListeleAsync();
        var veterinerler = await _veterinerler.ListeleAsync();
        return View(new YonetimOzetViewModel
        {
            KlinikAdi = klinik?.Ad ?? "Klinik kaydı yok",
            HizmetSayisi = hizmetler.Count,
            AktifHizmetSayisi = hizmetler.Count(h => h.Aktif),
            VeterinerSayisi = veterinerler.Count,
            AktifVeterinerSayisi = veterinerler.Count(v => v.Aktif)
        });
    }
}
