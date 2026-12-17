using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

public class HizmetController : Controller
{
    private readonly IHizmetServisi _hizmetler;

    public HizmetController(IHizmetServisi hizmetler)
    {
        _hizmetler = hizmetler;
    }

    public async Task<IActionResult> Index()
    {
        var sadeceAktif = !User.IsInRole(Rol.Admin);
        var liste = await _hizmetler.ListeleAsync(sadeceAktif);
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kayit = await _hizmetler.GetirAsync(id);
        if (kayit is null || (!kayit.Aktif && !User.IsInRole(Rol.Admin)))
            return Bulunamadi();
        return View(kayit);
    }

    [Authorize(Roles = Rol.Admin)]
    public IActionResult Olustur()
    {
        return View(new Hizmet { Aktif = true, SureDakika = 30, Ucret = 0 });
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    public async Task<IActionResult> Olustur([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        ModelState.Remove(nameof(Hizmet.Klinik));
        if (!ModelState.IsValid)
            return View(hizmet);

        var sonuc = await _hizmetler.EkleAsync(hizmet);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hizmet eklenemedi.");
            return View(hizmet);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Rol.Admin)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _hizmetler.GetirAsync(id);
        if (kayit is null)
            return Bulunamadi();
        return View(kayit);
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    public async Task<IActionResult> Duzenle([Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        ModelState.Remove(nameof(Hizmet.Klinik));
        if (!ModelState.IsValid)
            return View(hizmet);

        var sonuc = await _hizmetler.GuncelleAsync(hizmet);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hizmet güncellenemedi.");
            return View(hizmet);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Rol.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _hizmetler.GetirAsync(id);
        if (kayit is null)
            return Bulunamadi();
        return View(kayit);
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hizmetler.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Bulunamadi()
    {
        Response.StatusCode = 404;
        return View("Bulunamadi");
    }
}
