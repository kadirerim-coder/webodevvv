using System.Globalization;

namespace VetKlinik;

public static class Para
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Yazi(decimal tutar) => tutar.ToString("C", Turkce);
}
