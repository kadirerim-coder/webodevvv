using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.ViewComponents;

public class KlinikBaslikViewComponent : ViewComponent
{
    private readonly IKlinikServisi _klinik;

    public KlinikBaslikViewComponent(IKlinikServisi klinik)
    {
        _klinik = klinik;
    }

    public async Task<IViewComponentResult> InvokeAsync(string yer = "marka")
    {
        var klinik = await _klinik.GetirAsync();
        ViewData["yer"] = yer;
        return View(klinik);
    }
}
