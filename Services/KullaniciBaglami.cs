using System.Security.Claims;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class KullaniciBaglami
{
    public required string Id { get; init; }

    public bool Admin { get; init; }

    public bool Veteriner { get; init; }

    public bool Uye { get; init; }
}

public static class KullaniciBaglamiOkuyucu
{
    public static KullaniciBaglami? Oku(ClaimsPrincipal? kullanici)
    {
        if (kullanici?.Identity?.IsAuthenticated != true)
            return null;

        var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            return null;

        return new KullaniciBaglami
        {
            Id = id,
            Admin = kullanici.IsInRole(Rol.Admin),
            Veteriner = kullanici.IsInRole(Rol.Veteriner),
            Uye = kullanici.IsInRole(Rol.Uye)
        };
    }
}
