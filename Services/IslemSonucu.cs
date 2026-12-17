namespace VetKlinik.Services;

public class IslemSonucu
{
    public bool Basarili { get; init; }

    public string? Mesaj { get; init; }

    public static IslemSonucu Tamam(string mesaj) => new() { Basarili = true, Mesaj = mesaj };

    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
}
