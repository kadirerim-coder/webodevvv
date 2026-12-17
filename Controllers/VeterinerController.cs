using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class VeterinerController : Controller
{
    private readonly IVeterinerServisi _veterinerler;
    private readonly IHizmetServisi _hizmetler;

    public VeterinerController(IVeterinerServisi veterinerler, IHizmetServisi hizmetler)
    {
        _veterinerler = veterinerler;
        _hizmetler = hizmetler;
    }

    public async Task<IActionResult> Index()
    {
        var sadeceAktif = !User.IsInRole(Rol.Admin);
        var liste = await _veterinerler.ListeleAsync(sadeceAktif);
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kayit = await _veterinerler.GetirAsync(id);
        if (kayit is null || (!kayit.Aktif && !User.IsInRole(Rol.Admin)))
            return Bulunamadi();
        return View(kayit);
    }

    [Authorize(Roles = Rol.Admin)]
    public async Task<IActionResult> Olustur()
    {
        var form = new VeterinerFormViewModel
        {
            Aktif = true,
            Musaitlikler = MusaitlikSatiri.BosHafta()
        };
        return View(await Sayfa(form));
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    public async Task<IActionResult> Olustur(VeterinerSayfaViewModel model)
    {
        SifreyiDogrula(model.Form, yeniKayit: true);
        if (!ModelState.IsValid)
            return View(await Sayfa(model.Form));

        var sonuc = await _veterinerler.OlusturAsync(model.Form);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hekim eklenemedi.");
            return View(await Sayfa(model.Form));
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Rol.Admin)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _veterinerler.GetirAsync(id);
        if (kayit is null)
            return Bulunamadi();
        return View(await Sayfa(_veterinerler.FormaCevir(kayit)));
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, VeterinerSayfaViewModel model)
    {
        if (model.Form.Id != id)
            return Bulunamadi();

        SifreyiDogrula(model.Form, yeniKayit: false);
        if (!ModelState.IsValid)
            return View(await Sayfa(model.Form));

        var sonuc = await _veterinerler.GuncelleAsync(model.Form);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hekim güncellenemedi.");
            return View(await Sayfa(model.Form));
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Rol.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _veterinerler.GetirAsync(id);
        if (kayit is null)
            return Bulunamadi();
        return View(kayit);
    }

    [Authorize(Roles = Rol.Admin)]
    [HttpPost]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _veterinerler.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task<VeterinerSayfaViewModel> Sayfa(VeterinerFormViewModel form)
    {
        if (form.Musaitlikler.Count != 7)
            form.Musaitlikler = MusaitlikSatiri.BosHafta();

        return new VeterinerSayfaViewModel
        {
            Form = form,
            Hizmetler = await _hizmetler.ListeleAsync()
        };
    }

    private void SifreyiDogrula(VeterinerFormViewModel form, bool yeniKayit)
    {
        if (yeniKayit && string.IsNullOrWhiteSpace(form.Sifre))
            ModelState.AddModelError("Form.Sifre", "Şifre zorunludur.");
        else if (!string.IsNullOrWhiteSpace(form.Sifre) && form.Sifre.Length < 3)
            ModelState.AddModelError("Form.Sifre", "Şifre en az 3 karakter olmalıdır.");
    }

    private IActionResult Bulunamadi()
    {
        Response.StatusCode = 404;
        return View("Bulunamadi");
    }
}
