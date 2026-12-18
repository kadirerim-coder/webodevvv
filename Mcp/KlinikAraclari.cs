using System.ComponentModel;
using System.Globalization;
using System.Text;
using ModelContextProtocol.Server;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public class KlinikAraclari
{
    private readonly IRandevuServisi _randevular;
    private readonly IHayvanServisi _hayvanlar;
    private readonly IHttpContextAccessor _http;

    public KlinikAraclari(IRandevuServisi randevular, IHayvanServisi hayvanlar, IHttpContextAccessor http)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _http = http;
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, Destructive = false, OpenWorld = false), Description("Seçilen hizmet ve gün için boş hekimleri ve saatleri listeler. Hizmet süresi çakışmaya dahildir.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet kimliği")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd")] string tarih)
    {
        if (Kullanici() is null)
            return "Bu araç için giriş yapılmış bir kullanıcı gerekir.";
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır.";

        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        if (!sonuc.Bulundu || !sonuc.Gecerli)
            return sonuc.Mesaj ?? "Uygun saat bulunamadı.";
        if (sonuc.Saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde {sonuc.HizmetAdi} için uygun saat yok.";

        var metin = new StringBuilder();
        metin.AppendLine($"{gun:dd.MM.yyyy} — {sonuc.HizmetAdi}");
        foreach (var saat in sonuc.Saatler)
        {
            var bas = saat.Baslangic.Length >= 16 ? saat.Baslangic[11..] : saat.Baslangic;
            metin.AppendLine($"- {saat.VeterinerAdi} {bas}-{saat.Bitis} (hekim {saat.VeterinerId})");
        }
        return metin.ToString().TrimEnd();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, Destructive = false, OpenWorld = false), Description("Giriş yapan kullanıcının kendi hayvanı için geçmiş ve yaklaşan aşıları döner.")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı")] string hayvanAdi)
    {
        var kim = Kullanici();
        if (kim is null)
            return "Bu araç için giriş yapılmış bir kullanıcı gerekir.";
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return "Hayvan adı gerekli.";

        var takvimler = await _hayvanlar.AsiTakvimiAsync(kim, hayvanAdi);
        if (takvimler.Count == 0)
            return "Bu ada sahip, size ait bir hayvan bulunamadı.";

        var metin = new StringBuilder();
        foreach (var takvim in takvimler)
        {
            metin.AppendLine($"{takvim.HayvanAdi} ({takvim.Tur})");
            metin.AppendLine("Geçmiş:");
            if (takvim.Gecmis.Count == 0)
                metin.AppendLine("- Kayıt yok");
            foreach (var asi in takvim.Gecmis)
                metin.AppendLine($"- {asi.AsiAdi}, uygulama {asi.UygulamaTarihi}, sonraki doz {asi.SonrakiDozTarihi}");
            metin.AppendLine("Yaklaşan:");
            if (takvim.Yaklasan.Count == 0)
                metin.AppendLine("- Yaklaşan doz yok");
            foreach (var asi in takvim.Yaklasan)
                metin.AppendLine($"- {asi.AsiAdi}, sonraki doz {asi.SonrakiDozTarihi}");
        }
        return metin.ToString().TrimEnd();
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("Hayvan sahibi için Bekliyor durumunda randevu oluşturur. Çakışma varsa nedenini yazar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan kimliği")] int hayvanId,
        [Description("Hizmet kimliği")] int hizmetId,
        [Description("Hekim kimliği")] int veterinerId,
        [Description("Başlangıç, yyyy-MM-ddTHH:mm")] string baslangic)
    {
        var kim = Kullanici();
        if (kim is null)
            return "Bu araç için giriş yapılmış bir kullanıcı gerekir.";
        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Başlangıç yyyy-MM-ddTHH:mm biçiminde olmalıdır.";

        var sonuc = await _randevular.OlusturAsync(kim, hayvanId, hizmetId, veterinerId, zaman);
        if (!sonuc.Basarili)
            return sonuc.Mesaj ?? "Randevu oluşturulamadı.";
        return $"Randevu oluşturuldu. Durum: Bekliyor. No: {sonuc.KayitId}. {sonuc.Mesaj}";
    }

    private KullaniciBaglami? Kullanici() => KullaniciBaglamiOkuyucu.Oku(_http.HttpContext?.User);
}
