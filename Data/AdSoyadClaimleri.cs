using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class AdSoyadClaimleri : UserClaimsPrincipalFactory<UygulamaKullanicisi, IdentityRole>
{
    public AdSoyadClaimleri(
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
        RoleManager<IdentityRole> rolYoneticisi,
        IOptions<IdentityOptions> secenekler)
        : base(kullaniciYoneticisi, rolYoneticisi, secenekler)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(UygulamaKullanicisi kullanici)
    {
        var kimlik = await base.GenerateClaimsAsync(kullanici);
        kimlik.AddClaim(new Claim("AdSoyad", kullanici.AdSoyad));
        return kimlik;
    }
}
