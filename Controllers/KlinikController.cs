using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Rol.Admin)]
public class KlinikController : Controller
{
    private readonly IKlinikServisi _klinik;

    public KlinikController(IKlinikServisi klinik)
    {
        _klinik = klinik;
    }

    public async Task<IActionResult> Duzenle()
    {
        var klinik = await _klinik.GetirAsync();
        if (klinik is null)
            return Bulunamadi();
        return View(_klinik.FormaCevir(klinik));
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(KlinikFormViewModel model)
    {
        if (model.Saatler.Count != 7)
            model.Saatler = BosSaatler();

        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _klinik.GuncelleAsync(model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Klinik güncellenemedi.");
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Duzenle));
    }

    private static List<CalismaSaatiSatiri> BosSaatler()
    {
        return GunAdlari.Sirali.Select(gun => new CalismaSaatiSatiri
        {
            Gun = gun,
            Kapali = false,
            Acilis = new TimeOnly(9, 0),
            Kapanis = new TimeOnly(19, 0)
        }).ToList();
    }

    private IActionResult Bulunamadi()
    {
        Response.StatusCode = 404;
        return View("Bulunamadi");
    }
}
