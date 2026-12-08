using System.Net;
using System.Text;
using System.Text.Json;

namespace Translator.Core;

public sealed record Dil(string Kod, string Ad, bool SagdanSola = false)
{
    public override string ToString() => Ad;
}

public sealed class CeviriHatasi(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class CeviriServisi(HttpClient istemci)
{
    public const int BaytSiniri = 500;

    public async Task<string> CevirAsync(
        string metin, Dil kaynak, Dil hedef, CancellationToken iptal = default)
    {
        string? girdiHatasi = GirdiyiDogrula(metin, kaynak, hedef);
        if (girdiHatasi is not null)
            throw new CeviriHatasi(girdiHatasi);

        var dilCifti = Uri.EscapeDataString($"{kaynak.Kod}|{hedef.Kod}");
        var sorgu = Uri.EscapeDataString(metin.Trim());
        var adres = $"https://api.mymemory.translated.net/get?q={sorgu}&langpair={dilCifti}";

        try
        {
            using var yanit = await istemci.GetAsync(adres, iptal);
            if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                throw KotaHatasi();

            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi("Çeviri servisine şu anda ulaşılamıyor. Daha sonra tekrar deneyin.");

            await using var akis = await yanit.Content.ReadAsStreamAsync(iptal);
            using var belge = await JsonDocument.ParseAsync(akis, cancellationToken: iptal);
            return CeviriyiOku(belge.RootElement);
        }
        catch (HttpRequestException hata)
        {
            throw new CeviriHatasi("Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.", hata);
        }
        catch (OperationCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new CeviriHatasi("Çeviri isteği zaman aşımına uğradı. Tekrar deneyin.", hata);
        }
        catch (JsonException hata)
        {
            throw new CeviriHatasi("Servis yanıtı okunamadı. Biraz sonra tekrar deneyin.", hata);
        }
    }

    public static string? GirdiyiDogrula(string metin, Dil kaynak, Dil hedef)
    {
        if (string.IsNullOrWhiteSpace(metin))
            return "Çevirmek istediğiniz metni yazın.";
        if (kaynak.Kod == hedef.Kod)
            return "Kaynak ve hedef dil farklı olmalıdır.";
        if (Encoding.UTF8.GetByteCount(metin.Trim()) > BaytSiniri)
            return $"Metin {BaytSiniri} baytı aşıyor. Metni kısaltıp tekrar deneyin.";
        return null;
    }

    private static string CeviriyiOku(JsonElement kok)
    {
        if (kok.ValueKind != JsonValueKind.Object || !kok.TryGetProperty("responseStatus", out var durum))
            throw new CeviriHatasi("Servis yanıtının biçimi beklenenden farklı.");

        if (!int.TryParse(durum.ToString(), out int kod))
            throw new CeviriHatasi("Servis yanıtının biçimi beklenenden farklı.");

        if (kod is 403 or 429)
            throw KotaHatasi();
        if (kod != 200)
            throw new CeviriHatasi("Çeviri servisi isteği işleyemedi. Dil çiftini veya metni değiştirip tekrar deneyin.");

        if (kok.TryGetProperty("responseData", out var veri) &&
            veri.ValueKind == JsonValueKind.Object &&
            veri.TryGetProperty("translatedText", out var metin) &&
            metin.ValueKind == JsonValueKind.String)
        {
            string sonuc = WebUtility.HtmlDecode(metin.GetString()!).Trim();
            if (sonuc.Length > 0)
                return sonuc;
        }

        throw new CeviriHatasi("Servis bir çeviri döndürmedi. Metni değiştirip tekrar deneyin.");
    }

    private static CeviriHatasi KotaHatasi() =>
        new("Çeviri servisi kullanım sınırına ulaştı. Daha sonra tekrar deneyin.");
}
