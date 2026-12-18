using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class HayvanController : Controller
{
    private readonly IHayvanServisi _hayvanlar;
    private readonly IWebHostEnvironment _ortam;

    public HayvanController(IHayvanServisi hayvanlar, IWebHostEnvironment ortam)
    {
        _hayvanlar = hayvanlar;
        _ortam = ortam;
    }

    public async Task<IActionResult> Index()
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        return View(await _hayvanlar.ListeleAsync(kim));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _hayvanlar.GetirAsync(id, kim);
        if (kayit is null)
            return Bulunamadi();
        ViewData["Yazabilir"] = kim.Admin || kayit.SahipId == kim.Id;
        ViewData["AsiYazabilir"] = true;
        return View(kayit);
    }

    [Authorize(Roles = Rol.Uye)]
    public IActionResult Olustur()
    {
        return View(new HayvanFormViewModel());
    }

    [Authorize(Roles = Rol.Uye)]
    [HttpPost]
    public async Task<IActionResult> Olustur(HayvanFormViewModel model)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();

        var fotograf = await FotografHazirlaAsync(model.Fotograf);
        if (fotograf.Hata is not null)
            ModelState.AddModelError(nameof(model.Fotograf), fotograf.Hata);
        if (!ModelState.IsValid)
        {
            FotografSil(fotograf.Yol);
            return View(model);
        }

        var sonuc = await _hayvanlar.EkleAsync(kim, model.Ad, model.Tur, model.Irk, model.DogumTarihi, model.Kilo, fotograf.Yol);
        if (!sonuc.Basarili)
        {
            FotografSil(fotograf.Yol);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hayvan kaydı oluşturulamadı.");
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.KayitId });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _hayvanlar.GetirAsync(id, kim);
        if (kayit is null || (!kim.Admin && kayit.SahipId != kim.Id))
            return Bulunamadi();

        return View(new HayvanFormViewModel
        {
            Id = kayit.Id,
            Ad = kayit.Ad,
            Tur = kayit.Tur,
            Irk = kayit.Irk,
            DogumTarihi = kayit.DogumTarihi,
            Kilo = kayit.Kilo,
            MevcutFotograf = kayit.FotografYolu
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(HayvanFormViewModel model)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();

        var mevcut = await _hayvanlar.GetirAsync(model.Id, kim);
        if (mevcut is null || (!kim.Admin && mevcut.SahipId != kim.Id))
            return Bulunamadi();

        var fotograf = await FotografHazirlaAsync(model.Fotograf);
        if (fotograf.Hata is not null)
            ModelState.AddModelError(nameof(model.Fotograf), fotograf.Hata);
        if (!ModelState.IsValid)
        {
            FotografSil(fotograf.Yol);
            model.MevcutFotograf = mevcut.FotografYolu;
            return View(model);
        }

        var yol = fotograf.Yol ?? mevcut.FotografYolu;
        var sonuc = await _hayvanlar.GuncelleAsync(kim, model.Id, model.Ad, model.Tur, model.Irk, model.DogumTarihi, model.Kilo, yol);
        if (!sonuc.Basarili)
        {
            FotografSil(fotograf.Yol);
            model.MevcutFotograf = mevcut.FotografYolu;
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Hayvan kaydı güncellenemedi.");
            return View(model);
        }

        if (fotograf.Yol is not null)
            FotografSil(mevcut.FotografYolu);
        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _hayvanlar.GetirAsync(id, kim);
        if (kayit is null || (!kim.Admin && kayit.SahipId != kim.Id))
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
        var kayit = await _hayvanlar.GetirAsync(id, kim);
        var sonuc = await _hayvanlar.SilAsync(kim, id);
        if (sonuc.Basarili)
            FotografSil(kayit?.FotografYolu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> AsiOlustur(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var hayvan = await _hayvanlar.GetirAsync(id, kim);
        if (hayvan is null)
            return Bulunamadi();
        return View(new AsiFormViewModel { EvcilHayvanId = hayvan.Id, HayvanAdi = hayvan.Ad });
    }

    [HttpPost]
    public async Task<IActionResult> AsiOlustur(AsiFormViewModel model)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _hayvanlar.AsiKaydetAsync(kim, null, model.EvcilHayvanId, model.AsiAdi, model.UygulamaTarihi, model.SonrakiDozTarihi, model.NotMetni);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = model.EvcilHayvanId });
    }

    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _hayvanlar.AsiGetirAsync(id, kim);
        if (kayit is null)
            return Bulunamadi();
        return View(new AsiFormViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            HayvanAdi = kayit.EvcilHayvan.Ad,
            AsiAdi = kayit.AsiAdi,
            UygulamaTarihi = kayit.UygulamaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            NotMetni = kayit.NotMetni
        });
    }

    [HttpPost]
    public async Task<IActionResult> AsiDuzenle(AsiFormViewModel model)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _hayvanlar.AsiKaydetAsync(kim, model.Id, model.EvcilHayvanId, model.AsiAdi, model.UygulamaTarihi, model.SonrakiDozTarihi, model.NotMetni);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = model.EvcilHayvanId });
    }

    public async Task<IActionResult> AsiSil(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var kayit = await _hayvanlar.AsiGetirAsync(id, kim);
        if (kayit is null)
            return Bulunamadi();
        return View(kayit);
    }

    [HttpPost]
    [ActionName("AsiSil")]
    public async Task<IActionResult> AsiSilOnay(int id)
    {
        var kim = Kim();
        if (kim is null)
            return Challenge();
        var sonuc = await _hayvanlar.AsiSilAsync(kim, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        if (sonuc.Basarili && sonuc.KayitId is int hayvanId)
            return RedirectToAction(nameof(Detay), new { id = hayvanId });
        return RedirectToAction(nameof(Index));
    }

    private KullaniciBaglami? Kim() => KullaniciBaglamiOkuyucu.Oku(User);

    private async Task<(string? Yol, string? Hata)> FotografHazirlaAsync(IFormFile? dosya)
    {
        if (dosya is null || dosya.Length == 0)
            return (null, null);
        if (dosya.Length > 2 * 1024 * 1024)
            return (null, "Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = dosya.ContentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };
        if (uzanti is null)
            return (null, "Fotoğraf jpg, png veya webp olmalıdır.");

        var klasor = Path.Combine(_ortam.WebRootPath, "fotograflar");
        Directory.CreateDirectory(klasor);
        var ad = $"{Guid.NewGuid():N}{uzanti}";
        await using var akis = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return ($"/fotograflar/{ad}", null);
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol) || !yol.StartsWith("/fotograflar/", StringComparison.Ordinal))
            return;
        var ad = Path.GetFileName(yol);
        var tam = Path.Combine(_ortam.WebRootPath, "fotograflar", ad);
        if (System.IO.File.Exists(tam))
            System.IO.File.Delete(tam);
    }

    private IActionResult Bulunamadi()
    {
        Response.StatusCode = 404;
        return View("Bulunamadi");
    }
}
