namespace VetKlinik.ViewModels;

public class YonetimOzetViewModel
{
    public string KlinikAdi { get; init; } = string.Empty;

    public int HizmetSayisi { get; init; }

    public int AktifHizmetSayisi { get; init; }

    public int VeterinerSayisi { get; init; }

    public int AktifVeterinerSayisi { get; init; }

    public int BekleyenRandevu { get; init; }
}
