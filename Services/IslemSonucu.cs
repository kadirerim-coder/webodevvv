namespace VetKlinik.Services;

public class IslemSonucu
{
    public bool Basarili { get; init; }

    public string? Mesaj { get; init; }

    public int? KayitId { get; init; }

    public static IslemSonucu Tamam(string mesaj, int? kayitId = null) => new() { Basarili = true, Mesaj = mesaj, KayitId = kayitId };

    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
}
