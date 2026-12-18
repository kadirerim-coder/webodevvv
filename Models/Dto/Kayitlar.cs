namespace VetKlinik.Models.Dto;

public record VeterinerOzetDto(int Id, string AdSoyad, string Unvan, string UzmanlikAlanlari, bool Aktif, IReadOnlyList<string> Hizmetler);

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, string Baslangic, string Bitis);

public record AsiSatiriDto(int Id, string AsiAdi, string UygulamaTarihi, string SonrakiDozTarihi, string? NotMetni);

public record AsiTakvimDto(int HayvanId, string HayvanAdi, string Tur, IReadOnlyList<AsiSatiriDto> Gecmis, IReadOnlyList<AsiSatiriDto> Yaklasan);

public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, decimal Ciro);

public record RandevuDto(
    int Id,
    string HayvanAdi,
    string SahipAdi,
    string HizmetAdi,
    string VeterinerAdi,
    string Baslangic,
    string Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum,
    string? KararNotu,
    string? MuayeneNotu);

public class SaatSorguSonucu
{
    public bool Bulundu { get; init; } = true;

    public bool Gecerli { get; init; } = true;

    public string? Mesaj { get; init; }

    public string? HizmetAdi { get; init; }

    public IReadOnlyList<UygunSaatDto> Saatler { get; init; } = [];

    public static SaatSorguSonucu Tamam(string hizmetAdi, IReadOnlyList<UygunSaatDto> saatler) =>
        new() { HizmetAdi = hizmetAdi, Saatler = saatler };

    public static SaatSorguSonucu Hata(string mesaj) =>
        new() { Gecerli = false, Mesaj = mesaj };

    public static SaatSorguSonucu Yok(string mesaj) =>
        new() { Bulundu = false, Gecerli = false, Mesaj = mesaj };
}
