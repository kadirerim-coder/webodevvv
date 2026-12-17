using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<UygulamaKullanicisi> _kullanicilar;
    private readonly SignInManager<UygulamaKullanicisi> _giris;

    public HesapController(UserManager<UygulamaKullanicisi> kullanicilar, SignInManager<UygulamaKullanicisi> giris)
    {
        _kullanicilar = kullanicilar;
        _giris = giris;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new GirisViewModel { DonusAdresi = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _giris.PasswordSignInAsync(model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);
        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.DonusAdresi) && Url.IsLocalUrl(model.DonusAdresi))
                return Redirect(model.DonusAdresi);
            return RedirectToAction("Index", "Home");
        }

        if (sonuc.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Hesap kısa süre kilitlendi.");
        else
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

        return View(model);
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new KayitViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new UygulamaKullanicisi
        {
            UserName = model.Eposta.Trim(),
            Email = model.Eposta.Trim(),
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim()
        };

        var sonuc = await _kullanicilar.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await _kullanicilar.AddToRoleAsync(kullanici, Rol.Uye);
        await _giris.SignInAsync(kullanici, isPersistent: false);
        TempData["Basari"] = "Üyeliğiniz oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await _giris.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await _kullanicilar.GetUserAsync(User);
        if (kullanici is null)
            return RedirectToAction(nameof(Giris));

        var roller = await _kullanicilar.GetRolesAsync(kullanici);
        return View(new ProfilViewModel
        {
            AdSoyad = kullanici.AdSoyad,
            Eposta = kullanici.Email ?? string.Empty,
            Telefon = kullanici.PhoneNumber,
            Roller = roller.ToList()
        });
    }

    public IActionResult ErisimYok()
    {
        return View();
    }
}
