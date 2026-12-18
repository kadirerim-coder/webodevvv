using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuServisi _randevular;
    private readonly IHayvanServisi _hayvanlar;
    private readonly IHizmetServisi _hizmetler;

    public RandevuController(IRandevuServisi randevular, IHayvanServisi hayvanlar, IHizmetServisi hizmetler)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _hizmetler = hizmetler;
    }

    public async Task<IActionResult> Index()
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        ViewData["SahipGoster"] = kim.Admin || kim.Veteriner;
        return View(await _randevular.ListeleAsync(kim));
    }

    [Authorize(Roles = Rol.Uye)]
    public async Task<IActionResult> Olustur()
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        return View(await FormuDoldurAsync(kim, new RandevuOlusturViewModel()));
    }

    [Authorize(Roles = Rol.Uye)]
    [HttpPost]
    public async Task<IActionResult> Olustur([Bind("EvcilHayvanId,HizmetId,VeterinerId,Baslangic")] RandevuOlusturViewModel model)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();

        if (model.EvcilHayvanId <= 0)
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Hayvan seçin.");
        if (model.HizmetId <= 0)
            ModelState.AddModelError(nameof(model.HizmetId), "Hizmet seçin.");
        if (!DateTime.TryParseExact(model.Baslangic, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            ModelState.AddModelError(string.Empty, "Listeden bir saat seçin.");
        if (model.VeterinerId <= 0)
            ModelState.AddModelError(string.Empty, "Listeden bir hekim ve saat seçin.");

        if (!ModelState.IsValid)
            return View(await FormuDoldurAsync(kim, model));

        var sonuc = await _randevular.OlusturAsync(kim, model.EvcilHayvanId, model.HizmetId, model.VeterinerId, baslangic);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Randevu oluşturulamadı.");
            return View(await FormuDoldurAsync(kim, model));
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.KayitId });
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _randevular.GetirAsync(id, kim);
        if (kayit is null)
            return Bulunamadi();

        ViewData["Karar"] = kim.Admin || kayit.Veteriner.KullaniciId == kim.Id;
        ViewData["Not"] = kim.Admin || kayit.Veteriner.KullaniciId == kim.Id;
        ViewData["Iptal"] = kayit.EvcilHayvan.SahipId == kim.Id;
        ViewData["Sil"] = kim.Admin || kayit.EvcilHayvan.SahipId == kim.Id;
        return View(kayit);
    }

    [HttpPost]
    public async Task<IActionResult> Karar(int id, bool onay, string? kararNotu)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var sonuc = await _randevular.KararVerAsync(kim, id, onay, kararNotu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Not(int id, string? muayeneNotu)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var sonuc = await _randevular.MuayeneNotuAsync(kim, id, muayeneNotu ?? string.Empty);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Iptal(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var sonuc = await _randevular.IptalAsync(kim, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _randevular.GetirAsync(id, kim);
        if (kayit is null)
            return Bulunamadi();
        return View(kayit);
    }

    [HttpPost]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var sonuc = await _randevular.SilAsync(kim, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = $"{Rol.Admin},{Rol.Veteriner}")]
    public IActionResult Rapor()
    {
        return View();
    }

    private async Task<RandevuOlusturViewModel> FormuDoldurAsync(KullaniciBaglami kim, RandevuOlusturViewModel model)
    {
        model.Hayvanlar = (await _hayvanlar.ListeleAsync(kim)).Where(h => h.SahipId == kim.Id).ToList();
        model.Hizmetler = (await _hizmetler.ListeleAsync(true)).ToList();
        return model;
    }

    private KullaniciBaglami? Kim() => KullaniciBaglamiOkuyucu.Oku(User);

    private IActionResult Bulunamadi()
    {
        Response.StatusCode = 404;
        return View("Bulunamadi");
    }
}
