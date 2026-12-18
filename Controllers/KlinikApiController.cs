using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dto;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[ApiController]
[Route("api")]
[Authorize]
[IgnoreAntiforgeryToken]
public class KlinikApiController : ControllerBase
{
    private readonly IRandevuServisi _randevular;
    private readonly IHayvanServisi _hayvanlar;

    public KlinikApiController(IRandevuServisi randevular, IHayvanServisi hayvanlar)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
    }

    [HttpGet("veterinerler")]
    public async Task<ActionResult<IReadOnlyList<VeterinerOzetDto>>> Veterinerler()
    {
        return Ok(await _randevular.HekimleriListeleAsync());
    }

    [HttpGet("uygun-saatler")]
    public async Task<IActionResult> UygunSaatler([FromQuery] int hizmetId, [FromQuery] string? tarih)
    {
        if (hizmetId <= 0)
            return BadRequest(new { mesaj = "Hizmet seçin." });
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return BadRequest(new { mesaj = "Tarih yyyy-MM-dd biçiminde olmalıdır." });

        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        if (!sonuc.Bulundu)
            return NotFound(new { mesaj = sonuc.Mesaj });
        if (!sonuc.Gecerli)
            return BadRequest(new { mesaj = sonuc.Mesaj });
        return Ok(new { hizmet = sonuc.HizmetAdi, saatler = sonuc.Saatler });
    }

    [HttpGet("hayvanlar/{id:int}/asilar")]
    public async Task<IActionResult> Asilar(int id)
    {
        var kim = KullaniciBaglamiOkuyucu.Oku(User);
        if (kim is null)
            return Unauthorized();
        var takvim = await _hayvanlar.AsiTakvimiAsync(kim, id);
        if (takvim is null)
            return NotFound(new { mesaj = "Hayvan bulunamadı." });
        return Ok(takvim);
    }

    [HttpGet("rapor/hizmetler")]
    public async Task<IActionResult> Rapor()
    {
        var kim = KullaniciBaglamiOkuyucu.Oku(User);
        if (kim is null)
            return Unauthorized();
        if (!kim.Admin && !kim.Veteriner)
            return StatusCode(StatusCodes.Status403Forbidden, new { mesaj = "Bu rapor için yönetici veya hekim yetkisi gerekir." });
        return Ok(await _randevular.HizmetRaporuAsync());
    }

    [HttpGet("randevular/{id:int}")]
    public async Task<IActionResult> Randevu(int id)
    {
        var kim = KullaniciBaglamiOkuyucu.Oku(User);
        if (kim is null)
            return Unauthorized();
        var kayit = await _randevular.GetirDtoAsync(id, kim);
        if (kayit is null)
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        return Ok(kayit);
    }

    [HttpPost("randevular")]
    public async Task<IActionResult> RandevuOlustur([FromBody] RandevuIstegi? istek)
    {
        var kim = KullaniciBaglamiOkuyucu.Oku(User);
        if (kim is null)
            return Unauthorized();
        if (istek is null || istek.EvcilHayvanId <= 0 || istek.HizmetId <= 0 || istek.VeterinerId <= 0 || istek.Baslangic == default)
            return BadRequest(new { mesaj = "Hayvan, hizmet, hekim ve başlangıç zamanı zorunludur." });

        var sonuc = await _randevular.OlusturAsync(kim, istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic);
        if (!sonuc.Basarili || sonuc.KayitId is not int id)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        var kayit = await _randevular.GetirDtoAsync(id, kim);
        return Created($"/api/randevular/{id}", kayit);
    }

    public class RandevuIstegi
    {
        public int EvcilHayvanId { get; set; }

        public int HizmetId { get; set; }

        public int VeterinerId { get; set; }

        public DateTime Baslangic { get; set; }
    }
}
