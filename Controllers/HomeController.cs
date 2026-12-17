using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly IKlinikServisi _klinik;
    private readonly IHizmetServisi _hizmetler;
    private readonly IVeterinerServisi _veterinerler;

    public HomeController(IKlinikServisi klinik, IHizmetServisi hizmetler, IVeterinerServisi veterinerler)
    {
        _klinik = klinik;
        _hizmetler = hizmetler;
        _veterinerler = veterinerler;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _klinik.GetirAsync(),
            Hizmetler = await _hizmetler.ListeleAsync(sadeceAktif: true),
            Veterinerler = await _veterinerler.ListeleAsync(sadeceAktif: true)
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
