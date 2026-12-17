namespace VetKlinik.ViewModels;

public class ProfilViewModel
{
    public string AdSoyad { get; init; } = string.Empty;

    public string Eposta { get; init; } = string.Empty;

    public string? Telefon { get; init; }

    public IReadOnlyList<string> Roller { get; init; } = [];
}
